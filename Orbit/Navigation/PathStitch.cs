using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Orbit.Navigation;

/// <summary>
/// Recovers long routes that Unity's NavMesh.CalculatePath gives up on. On a long, winding route
/// the forward search runs out of nodes and returns PathPartial, ending short of the goal (Reserve
/// D-2: the end sits straight above the bunker), while the same route searched backwards, and
/// each shorter leg of it, comes back complete. When a forward path is partial this searches the
/// reverse route, takes stepping stones from its corners and checks every forward leg. Only a
/// chain of complete forward legs is accepted, so a one-way drop or link never gets walked the
/// wrong way. Anything that fails keeps the original partial verdict.
/// </summary>
internal static class PathStitch
{
    /// <summary>Endpoint tolerance, the same 1 m the reachability check uses.</summary>
    internal const float EndTolerance = 1f;
    /// <summary>Most legs tried. Budget: 1 reverse query + at most 2+3+4 leg queries.</summary>
    internal const int MaxLegs = 4;

    internal static int Attempts;
    internal static int Stitched;

    private static NavMeshPath _scratch;

    internal static Search Begin(Vector3 origin, Vector3 target, NavMeshPathStatus status, Vector3[] corners)
    {
        if (status != NavMeshPathStatus.PathPartial || corners is not { Length: > 0 } || Near(corners[^1], target))
            return null;
        Attempts++;
        return new Search(origin, target, corners[^1]);
    }

    internal sealed class Search(Vector3 origin, Vector3 target, Vector3 partialEnd)
    {
        private readonly ulong _revision = Api.OrbitDoorEvents.NavigationRevision;
        private bool _forward, _verify;
        private Vector3 _relay = partialEnd;
        private readonly List<int> _relays = new(MaxLegs);
        private readonly List<Vector3> _path = new();
        private Vector3[] _route;
        private float[] _along;
        private int _legs = 2, _nextLeg;

        internal bool Pending { get; private set; } = true;
        internal Vector3[] Corners { get; private set; }

        internal void Step()
        {
            if (!Pending) return;
            if (_revision != Api.OrbitDoorEvents.NavigationRevision)
            {
                Pending = false;
                return;
            }
            if (_forward)
            {
                ContinueForward();
                return;
            }
            if (_route == null)
            {
                if (!Query(target, origin, out var back) || back.Length < 3
                    || !Near(back[0], target) || !Near(back[^1], origin))
                {
                    _forward = _verify = true;
                    Pending = !Near(origin, _relay);
                    return;
                }
                _route = (Vector3[])back.Clone();
                Array.Reverse(_route);
                _along = new float[_route.Length];
                for (int i = 1; i < _route.Length; i++)
                    _along[i] = _along[i - 1] + Vector3.Distance(_route[i - 1], _route[i]);
                Pending = _along[^1] > 0f;
                PickRelays(_along, _legs, _relays);
                return;
            }

            var from = _nextLeg == 0 ? origin : _path[^1];
            var last = _nextLeg == _relays.Count;
            var to = last ? target : _route[_relays[_nextLeg]];
            if (!Query(from, to, out var part) || part.Length == 0 || !Near(part[0], from)
                || !Near(part[^1], to)
                || (_nextLeg > 0 && !Joins(part[0], from)))
            {
                _legs++;
                _nextLeg = 0;
                _path.Clear();
                Pending = _legs <= MaxLegs;
                if (Pending) PickRelays(_along, _legs, _relays);
                return;
            }

            for (int i = _path.Count == 0 ? 0 : 1; i < part.Length; i++) _path.Add(part[i]);
            _nextLeg++;
            if (!last) return;
            Finish();
        }

        private static bool Joins(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= .000001f;

        private void ContinueForward()
        {
            var from = _path.Count == 0 ? origin : _path[^1];
            var to = _verify ? _relay : target;
            Pending = false;
            _scratch ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _scratch)) return;
            Vector3[] part = _scratch.corners;
            if (part is not { Length: > 1 } || !Joins(part[0], from) || Near(from, part[^1])) return;
            if (!_verify && _scratch.status == NavMeshPathStatus.PathPartial && _nextLeg < MaxLegs - 1
                && !Near(part[^1], target) && (part[^1] - target).sqrMagnitude < (from - target).sqrMagnitude)
            {
                _relay = part[^1];
                _verify = Pending = true;
                return;
            }
            if (_scratch.status != NavMeshPathStatus.PathComplete || !Joins(part[^1], to)) return;
            for (int i = _path.Count == 0 ? 0 : 1; i < part.Length; i++) _path.Add(part[i]);
            _nextLeg++;
            if (!_verify) Finish();
            else
            {
                _verify = false;
                Pending = true;
            }
        }

        private void Finish()
        {
            Corners = _path.ToArray();
            Pending = false;
            if (++Stitched <= 30)
                Log.Info($"Path stitched: {origin} -> {target} in {_nextLeg} legs ({Corners.Length} corners); {Stitched}/{Attempts} partial paths recovered");
        }
    }

    /// <summary>Interior corner indexes nearest to each 1/legs share of the route length, strictly increasing.</summary>
    internal static void PickRelays(float[] along, int legs, List<int> relays)
    {
        relays.Clear();
        var n = along.Length;
        var total = along[n - 1];
        var last = 0;
        for (int k = 1; k < legs; k++)
        {
            var goal = total * k / legs;
            int best = -1;
            float bestGap = float.MaxValue;
            for (int i = last + 1; i < n - 1; i++)
            {
                var gap = Mathf.Abs(along[i] - goal);
                if (gap < bestGap) { bestGap = gap; best = i; }
            }
            if (best < 0) break;
            relays.Add(best);
            last = best;
        }
    }

    private static bool Query(Vector3 from, Vector3 to, out Vector3[] corners)
    {
        corners = null;
        _scratch ??= new NavMeshPath();
        if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _scratch)) return false;
        if (_scratch.status != NavMeshPathStatus.PathComplete) return false;
        corners = _scratch.corners;
        return corners != null;
    }

    private static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= EndTolerance * EndTolerance;
}
