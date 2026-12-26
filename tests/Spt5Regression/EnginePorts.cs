using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Orbit.Entities;
using Orbit.Interop;
using Orbit.Patches;
using UnityEngine;

public enum BotLogicDecision { Idle }
public enum EBotLinkResult { complete, extraConnect, superFail }

public sealed class AICoreLayer<T> : Il2CppObjectBase
{
    private static long _nextPointer;
    private readonly string _name;
    public int Priority { get; }
    public AICoreLayer(string name, int priority)
    {
        _name = name;
        Priority = priority;
        Pointer = (IntPtr)(++_nextPointer);
    }
    public string Name() => _name;
}

public sealed class BaseBrain
{
    public AICoreLayer<BotLogicDecision> CurLayerInfo { get; set; }
    public event Action<AICoreLayer<BotLogicDecision>> OnLayerChangedTo;

    public void Select(AICoreLayer<BotLogicDecision> layer)
    {
        CurLayerInfo = layer;
        Notify(layer);
    }

    public void Notify(AICoreLayer<BotLogicDecision> layer) => OnLayerChangedTo?.Invoke(layer);
}

namespace EFT
{
    public sealed class BotOwner
    {
        public readonly BrainPort Brain = new();
        public readonly BotMover Mover;
        public readonly Medicine Medecine = new();
        public readonly BotMemory Memory = new();
        public readonly Player GetPlayer = new();
        public Profile Profile { get; set; }
        public string ProfileId => Profile?.Id;
        public BewareBtr BewareBTR => null;
        public bool IsDead => false;
        public Vector3 Position { get => GetPlayer.Position; set => GetPlayer.Position = value; }
        public BotOwner() => Mover = new(this);
    }

    public sealed class BrainPort { public BaseBrain BaseBrain { get; } = new(); }
    public sealed class BotMover(BotOwner owner)
    {
        public readonly BotOwner _owner = owner;
        public bool _linkedToNavmeshInitially;
        public float _lastGoodCastPointTime, _prevPosLinkedTime, _prevOffsetGoodCastedTime = float.NegativeInfinity;
        public Vector3 _lastGoodCastPoint, _prevSuccessLinkedFrom, _prevLinkPos, PositionOnWayInner;
        public Vector3 _positionOnWayCasted, _prevOffsetGoodCasted;
        public bool Pause { get; set; }
        public bool IsMoving { get; set; }
        public Vector3? TargetPoint { get; set; }
        public int Stops { get; private set; }
        public int NativeFallbacks { get; private set; }
        public Vector3? SupportedLanding { get; set; }
        public void Stop() => Stops++;

        public bool FindBetterPosition(Vector3 castPoint, out Vector3 position)
        {
            var found = false;
            position = default;
            if (!OrbitMoverHandoffFallbackPatch.Prefix(this, ref found, ref position)) return found;
            NativeFallbacks++;
            position = new(100, 0, 0);
            return true;
        }

        public EBotLinkResult SetPlayerToNavMesh(Vector3 position, Vector3 offset, out Vector3 linked)
        {
#if !REFERENCE
            OrbitMoverHandoffLinkedPatch.Prefix(this);
#endif
            if (float.IsFinite(_prevOffsetGoodCastedTime)) linked = _prevOffsetGoodCasted;
            else FindBetterPosition(position, out linked);
            _owner.Position = linked;
            _owner.GetPlayer.Supported = linked == SupportedLanding;
            var result = _owner.GetPlayer.Supported ? EBotLinkResult.complete : EBotLinkResult.superFail;
            OrbitMoverHandoffLinkedPatch.Postfix(this, result);
            return result;
        }
    }
    public sealed record Profile(string Id)
    {
        public string Nickname => Id;
        public ProfileInfo Info { get; } = new();
    }
    public sealed class ProfileInfo { public ProfileSettings Settings { get; } = new(); }
    public sealed class ProfileSettings { public Role Role { get; set; } }
    public sealed class BotMemory { public object GoalEnemy { get; set; } public bool IsUnderFire { get; set; } }
    public sealed class BewareBtr { public bool ShallRunAway() => false; }
    public sealed class Player
    {
        public object HandsController { get; set; }
        public Vector3 Position { get; set; }
        public bool Supported { get; set; }
    }
    public interface IMedsController;
    public sealed class Medicine
    {
        public bool Using { get; set; }
        public SurgicalKit SurgicalKit => null;
        public FirstAid FirstAid => null;
    }
    public sealed class SurgicalKit { public bool HaveWork => false; }
    public sealed class FirstAid { public bool Have2Do => false; }
    public sealed class GameWorld { public object Component { get; set; } public object GetComponent(Type type) => Component; }
}

namespace Comfort.Common
{
    public static class Singleton<T> { public static T Instance { get; set; } }
}

namespace UnityEngine
{
    public sealed class Collider { }
    public static class Time { public static float time; public static int frameCount; }

    public readonly record struct Vector3(float x, float y, float z)
    {
        public static Vector3 zero => default;
        public float sqrMagnitude => x * x + y * y + z * z;
        public static float Distance(Vector3 a, Vector3 b) => MathF.Sqrt((a - b).sqrMagnitude);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    }

    public readonly record struct Vector2Int(int x, int y)
    {
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new(a.x - b.x, a.y - b.y);
        public static implicit operator Vector2(Vector2Int a) => new(a.x, a.y);
    }

    public record struct Vector2(float X, float Y)
    {
        public static Vector2 zero => default;
        public void Normalize() { }
        public static float Angle(Vector2 a, Vector2 b) => 0;
        public static Vector2 operator *(Vector2 point, float scale) => new(point.X * scale, point.Y * scale);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);
    }

    public static class Mathf
    {
        public static int Abs(int value) => Math.Abs(value);
        public static float Abs(float value) => MathF.Abs(value);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int CeilToInt(float value) => (int)MathF.Ceiling(value);
        public static float Sqrt(float value) => MathF.Sqrt(value);
    }

    public static class Random { public static Vector2 insideUnitCircle => new(1, 0); }
}

namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }
    public sealed class NavMeshPath { public NavMeshPathStatus status; public Il2CppStructArray<Vector3> corners; }
    public struct NavMeshHit { public Vector3 position; }
    public static class NavMesh
    {
        public const int AllAreas = -1;
        public static Func<Vector3, Vector3, (NavMeshPathStatus Status, Vector3[] Corners)> Route;
        public static Func<Vector3, bool> OnMesh;
        public static int Queries;
        public static bool CalculatePath(Vector3 from, Vector3 to, int areas, NavMeshPath path)
        {
            Queries++;
            (path.status, path.corners) = Route(from, to);
            return path.status != NavMeshPathStatus.PathInvalid;
        }
        public static bool SamplePosition(Vector3 point, out NavMeshHit hit, float radius, int mask)
        {
            hit = new() { position = point };
            return OnMesh(point);
        }
    }
}

namespace Orbit
{
    internal static class Plugin
    {
        internal static bool SainLoaded { get; set; }
        internal static PatrolHandoff TacticalHandoff { get; set; } = PatrolHandoff.Bind(false, null);
    }
    public static class Log
    {
        public static readonly List<string> Messages = new();
        public static void Debug(string message) => Messages.Add(message);
        public static void Info(string message) { }
        public static void Always(string message) { }
        public static void Warning(string message) { }
    }
}

namespace Orbit.Api
{
    public static class OrbitBotControl
    {
        public static bool IsBotExcluded(EFT.BotOwner bot) => false;
        public static bool IsBotSleepBlocked(EFT.BotOwner bot) => false;
    }
}

namespace Orbit.Brain
{
    public abstract class LayerPort { public abstract bool IsActive(); }
    public partial class OrbitBrainLayer : LayerPort
    {
        public OrbitBrainLayer(Agent agent)
        {
            _orbit = new();
            _restoreControl = () => { };
            _excluded = false;
            _agent = agent;
            _brain = agent.Bot.Brain.BaseBrain;
            _brain.OnLayerChangedTo += OnLayerChanged;
#if !REFERENCE
            _layerPriority = 19;
#endif
        }

        private EFT.BotOwner BotOwner => _agent.Bot;
    }
    public sealed class PatrolCare
    {
        public bool OwnsTreatment => false;
        public void Release() { }
        public void ObserveHands(bool medicineUsing, bool medicalHands) { }
    }
}

namespace Orbit.Core
{
    public sealed class BotRoster(Agent agent)
    {
        public Agent GetAgent(EFT.BotOwner bot) => ReferenceEquals(agent.Bot, bot) ? agent : null;
    }
    public sealed class OrbitManager { public BotExclusionsPort BotExclusions { get; } = new(); }
    public sealed class BotExclusionsPort { public bool IsCurrentLayer(EFT.BotOwner bot, Action restore) => true; }
}

namespace Orbit.Helpers
{
    internal enum TransitionPhase { WaypointSearch, TravelPlanning, SleepGroup, StrategySelection }
    internal static class PerformanceJournal
    {
        internal static bool Enabled => false;
        internal static IDisposable Measure(TransitionPhase phase, string label, string detail = null, int squad = -1) => null;
        internal static void Event(string name, string detail) { }
    }
    internal static class TransitionPerformance { internal static IDisposable Measure(TransitionPhase phase) => null; }
    internal static class PerfMonitor { internal static int NavJobsQueuedPeak; }
    internal static class ServerConfig
    {
        internal static PersonalitySettings Personalities { get; } = new();
        internal static MainSettings MainObjectives { get; } = new();
    }
    internal sealed class MainSettings
    {
        internal float SyntheticVisitCooldownSeconds => 10;
        internal float RoamSplinterRadius => 20;
    }
    internal sealed class PersonalitySettings
    {
        public string BrainsTimmy => "Timmy";
        public string BrainsCautious => "Rat";
        public string BrainsAggressive => "Chad";
        public string BrainsVeryAggressive => "GigaChad";
        public string BrainsAverage => "Normal";
    }
    internal static class BotTypes { internal static bool IsScav(this Role role) => role == Role.Scav; }
}

namespace Orbit.Sain
{
    public enum PersonalityArchetype { Average, Timmy, Cautious, Aggressive, VeryAggressive }
    internal static class GrenadeThreatReader { internal static void OnHandoff(Agent agent, string layer) { } }
}

namespace Orbit.Systems
{
    internal static class GhostSleepReadiness { internal static bool Ready(EFT.BotOwner bot) => true; }
    partial class DormancySystem
    {
        private readonly List<Agent> _dormantAgents = new();
        private int _windowSleeps;
        internal void EnterGhost(Squad squad) => SleepSquad(squad);
        private void SleepAgent(Agent agent) { agent.IsDormant = true; _dormantAgents.Add(agent); }
        private static bool IsWaking(Squad squad) => false;
        private static int SquadDormantCount(Squad squad) => squad.Members.Count(member => member.IsDormant);
        private static float MinSqrDistanceToHumans(Vector3 point) => 10000;
    }

    internal static class BotGroundPlacement
    {
        internal static bool HasSupport(EFT.Player player) => player.Supported;
    }

    internal static class BotLandingGuard
    {
        internal static bool TryHandoffLanding(EFT.BotOwner bot, out Vector3 landing)
        {
            var supported = bot.Mover.SupportedLanding;
            landing = supported.GetValueOrDefault();
            return supported.HasValue;
        }
    }

    internal sealed partial class OrbitMovementRecovery
    {
        public bool TryPrepareHandoff(Vector3 position, EFT.BotMover mover) => HandoffPending = true;
        private static bool Finite(Vector3 point) => float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
        private static bool TrySample(Vector3 point, out Vector3 sample) { sample = point; return Finite(point); }
    }
}
