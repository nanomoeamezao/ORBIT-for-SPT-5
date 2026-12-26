using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Orbit.Navigation;

internal sealed class SyntheticPatrolConnectivity
{
    private const int CandidateCount = 3;
    private readonly List<Vector3> _anchors = new();
    private readonly Dictionary<int, float> _retryAt = new();
    private readonly Dictionary<Vector2Int, Vector3> _connectedByCell = new();
    private readonly NavMeshPath _path = new();

    internal SyntheticPatrolConnectivity(IEnumerable<Vector3> anchors)
    {
        foreach (var anchor in anchors)
            if (NavMesh.SamplePosition(anchor, out var hit, 2f, NavMesh.AllAreas))
                _anchors.Add(hit.position);
        if (_anchors.Count == 0) Log.Debug("Synthetic patrol connectivity unavailable: no spawn entry or exfil on the navmesh");
    }

    internal bool Allows(int id) => !_retryAt.TryGetValue(id, out var retry)
        || float.IsPositiveInfinity(retry) || Time.time >= retry;

    internal IEnumerable<int> Check(int id, Vector2Int cell, Vector3 point)
    {
        if (_anchors.Count == 0 || _retryAt.TryGetValue(id, out var retry) && Time.time < retry) yield break;
        if (_connectedByCell.TryGetValue(cell, out var connected))
        {
            var reachesCell = NavMesh.CalculatePath(point, connected, NavMesh.AllAreas, _path) && Complete(connected);
            yield return 1;
            if (reachesCell)
            {
                _retryAt[id] = float.PositiveInfinity;
                yield break;
            }
        }

        var nearest = new List<Vector3>(CandidateCount);
        foreach (var anchor in _anchors)
        {
            var distance = (point - anchor).sqrMagnitude;
            var index = nearest.Count;
            while (index > 0 && distance < (point - nearest[index - 1]).sqrMagnitude) index--;
            if (index >= CandidateCount) continue;
            if (nearest.Count == CandidateCount) nearest.RemoveAt(CandidateCount - 1);
            nearest.Insert(index, anchor);
        }
        foreach (var target in nearest)
        {
            var queried = NavMesh.CalculatePath(point, target, NavMesh.AllAreas, _path);
            var direct = queried && Complete(target);
            var stitch = direct || !queried ? null : PathStitch.Begin(point, target, _path.status, _path.corners);
            yield return 1;
            while (stitch?.Pending == true)
            {
                stitch.Step();
                yield return 1;
            }
            if (!direct && stitch?.Corners == null) continue;
            _connectedByCell[cell] = point;
            _retryAt[id] = float.PositiveInfinity;
            yield break;
        }

        if (_retryAt.TryGetValue(id, out var verified) && float.IsPositiveInfinity(verified)) yield break;
        _retryAt[id] = Time.time + 30f;
        Log.Debug($"Synthetic patrol point {id} rejected at {point}: no route from point to patrol anchors in cell {cell}");
    }

    private bool Complete(Vector3 target)
        => _path.status == NavMeshPathStatus.PathComplete && _path.corners is { Length: > 0 } corners
            && (corners[^1] - target).sqrMagnitude <= 1f;
}
