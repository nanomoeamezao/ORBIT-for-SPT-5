using Orbit.Entities;
using Orbit.Navigation;
using Orbit.Systems;
using UnityEngine;

namespace Orbit.Entities
{
    public class Entity;
    public enum Role { Scav, Pmc }
    public sealed class Agent : Entity
    {
        public readonly EFT.BotOwner Bot = new();
        public bool IsActive, IsDormant;
        public Vector3 Position => Bot.Position;
        public float PostCombatHoldUntil;
        public Orbit.Brain.PatrolCare PatrolCare { get; } = new();
        internal StuckPort Stuck { get; } = new();
    }

    internal sealed class StuckPort { internal OrbitMovementRecovery Recovery { get; } = new(); }

    public sealed partial class Squad : Entity
    {
        public readonly SquadObjective Objective = new();
        public readonly List<Agent> Members = new();
        public readonly HashSet<int> CompletedPoiIds = new();
        public readonly Dictionary<int, float> RecentlyVisitedPoiCooldowns = new();
        public Agent Leader => Members[0];
        public int Size => Members.Count;
        public int Id => 1;
        public int TargetMembersCount => Size;
        public Role Role { get; set; }
        public float DormancySleptAt { get; set; }
        public MainObjective[] MainObjectives => null;
        public bool ExtractRequested { get; set; }
        public bool PendingDispatchCompletedCurrent, FailedDispatchWasExtract;
        public int ConsecutiveDispatchFailures;
        public float NextDispatchAttemptAt;
        public Vector3 FailedDispatchPosition;
    }

    public sealed class MainObjective { public bool Completed, AreaReturnDeferred; public float AreaStartedAt; public Vector2Int CellCoords; }
    public enum SquadObjectiveState { None, Active }
    public sealed class SquadObjective
    {
        public Waypoint Location, LocationPrevious;
        public SquadObjectiveState Status;
        public float StartTime, Duration;
        public bool DurationAdjusted;
    }
}

namespace Orbit.Navigation
{
    public enum WaypointCategory { Synthetic, LooseLoot, ContainerLoot, Corpse, Quest }
    public sealed record Waypoint(int Id, Vector3 Position, WaypointCategory Category = WaypointCategory.Synthetic);
    internal sealed class TravelRequest;
    internal sealed class TravelRoutePlanner
    {
        internal void Submit(NavJob job, Vector3[] corners, float now) => job.Path = corners;
        internal void Update(float now) { }
    }
}

namespace Orbit.Systems
{
    public partial class WaypointSystem
    {
        private const int IslandedFailureThreshold = 3, OwnKillCorpseMaxCellDistance = 2;
        private readonly Dictionary<int, int> _corpseKillerSquadId = new(), _claims = new();
        private readonly Dictionary<int, Vector2Int> _waypointCells = new();
        private readonly HashSet<int> _pathReachable = new(), _unreachable = new();
        private readonly Cell[,] _cells = new Cell[11, 11];
        private readonly Vector2[,] _advectionField = new Vector2[11, 11], _convergenceField = new Vector2[11, 11];
        private readonly Queue<Vector2Int> _validCellQueue = new();
        private readonly QuestScavs _questScavs = null;
        public readonly List<int> Attempted = new();
        public readonly List<Vector2Int> VisitedCells = new();
        public Func<Waypoint, Squad, bool> Reachable { get; set; } = (_, _) => true;
        public int CacheClears { get; private set; }

        public WaypointSystem()
        {
            for (var x = 0; x < _cells.GetLength(0); x++)
            for (var y = 0; y < _cells.GetLength(1); y++)
                _cells[x, y] = new();
        }

        public Waypoint Add(int id, Vector3 position)
        {
            var cell = WorldToCell(position);
            if (!_cells[cell.x, cell.y].HasWaypoints) _validCellQueue.Enqueue(cell);
            var point = new Waypoint(id, position);
            _cells[cell.x, cell.y].Waypoints.Add(point);
            _waypointCells[id] = cell;
            return point;
        }

        private bool IsWaypointReachable(Waypoint point, Squad squad)
        {
            if (_pathReachable.Contains(point.Id)) return true;
            if (_unreachable.Contains(point.Id) || _cachedDispatchPick) return false;
            Attempted.Add(point.Id);
            var reachable = Reachable(point, squad);
            (reachable ? _pathReachable : _unreachable).Add(point.Id);
            return reachable;
        }

        private IEnumerable<bool?> CheckWaypointReachability(Waypoint point, Squad squad)
        {
            var result = IsWaypointReachable(point, squad);
            yield return null;
            yield return result;
        }

        public void ClearSquadUnreachability(Squad squad) { _unreachable.Clear(); CacheClears++; }
        private static bool IsSquadKnownUnreachable(Squad squad, int id) => false;
        private static bool IsSquadPmc(Squad squad) => squad.Role == Role.Pmc;
        private static bool FactionLocalOnly(Entity entity) => entity is Squad { Role: Role.Scav };
        private static bool ObjectiveCombat(Squad squad) => false;
        private static bool RequiresReachabilityCheck(WaypointCategory category) => true;
        private static bool SquadOwnsQuest(Squad squad, Waypoint point) => true;
        private static bool SquadCanUseWaypoint(Squad squad, bool pmc, Waypoint point) => true;
        internal static MainObjective EngagedLootSweep(Squad squad) => null;
        private static bool SweepPointOutstanding(Squad squad, Waypoint point) => true;
        private static bool IsCurrentCellAnchorOfPendingMain(Squad squad, Vector2Int cell) => false;
        private static Vector2Int WorldToCell(Vector3 position) => new((int)MathF.Floor(position.x / 10f), (int)MathF.Floor(position.z / 10f));
        private static bool IsValidCell(Vector2Int cell) => (uint)cell.x < 11 && (uint)cell.y < 11;
        private Vector2Int ChooseAssignmentCell(Entity entity, Vector2Int intended)
        {
            VisitedCells.Add(intended);
            return intended;
        }
        private static Vector2 ComputeHomeAttraction(Entity entity, Vector2Int cell) => default;
        private static Vector2 ComputeMainObjectiveAttraction(Entity entity, Vector2Int cell) => default;
        private static Vector2 ScopedAttraction(Squad squad, Vector2Int cell) => default;
        private static void ClearSquadUnreachabilityForCell(Squad squad, Vector2Int cell) { }
        private static void PruneExfilSearches() { }
        private static void PruneMemberAccess() { }
        private static void ReleaseAssignment(Entity entity) { }
        private static Waypoint TryPickOwnKillCorpse(Squad squad) => null;
        private static Waypoint FindSweepPoint(Squad squad, Vector2Int cell) => null;
        private static Waypoint CommitWaypoint(Entity entity, Vector2Int cell, Waypoint point) => point;
        private Waypoint PickFromCell(Cell cell, Entity entity, Vector2Int coords)
            => cell.Waypoints.FirstOrDefault(point => IsWaypointReachable(point, (Squad)entity));
        internal static float XzDistanceSqr(Vector3 a, Vector3 b) => (a - b).sqrMagnitude;
        internal Waypoint FindNearestEligibleExfil(Squad squad) => null;
        internal bool ExfilSearchPending(Squad squad) => false;

        private sealed class Cell
        {
            public readonly List<Waypoint> Waypoints = new();
            public bool HasWaypoints => Waypoints.Count > 0;
        }

        private sealed class QuestScavs
        {
            internal bool AppliesTo(Squad squad) => false;
            internal Vector2 Pull(Vector3 position, out bool inZoneColumn) { inZoneColumn = false; return default; }
            internal float PatrolWeight(Waypoint point) => 0f;
        }
    }
}

namespace Orbit.Tasks.Strategies
{
    partial class GotoObjectiveStrategy(WaypointSystem waypointSystem)
    {
        private readonly Duration _moveTimeout = new();
        private sealed class Duration { public float SampleGaussian() => 5; }
        private static Vector3? GetInProgressMainAnchor(Squad squad) => null;
        private static void ShufflePickCoverPoints(SquadObjective objective, int count) { }
        public void Dispatch(Squad squad) => AssignNewObjective(squad);
    }
}
