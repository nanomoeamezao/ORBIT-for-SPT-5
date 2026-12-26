using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes;
using Orbit.Brain;
using Orbit.Entities;
using Orbit.Navigation;
using Orbit.Systems;
using UnityEngine;
using UnityEngine.AI;

public enum EBodyPart { Head, Chest, Stomach, LeftArm, RightArm, LeftLeg, RightLeg }
public static class LayersMaskController { public const int HighPolyWithTerrainMask = 1, Foliage = 2; }
namespace Comfort.Common { }
namespace Il2CppSystem { public class Nullable<T> { } }
namespace EFT.Ballistics { public interface IMedsController { } }
namespace UnityEngine
{
    public struct Vector3(float x, float y, float z)
    {
        public float x = x, y = y, z = z;
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude > 0 ? this * (1 / magnitude) : default;
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 forward => new(0, 0, 1);
        public static Vector3 back => new(0, 0, -1);
        public static Vector3 right => new(1, 0, 0);
        public static Vector3 left => new(-1, 0, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
    }
    public static class Mathf
    {
        public static float Abs(float x) => MathF.Abs(x);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
    }
    public enum QueryTriggerInteraction { Ignore }
    public struct RaycastHit { public Vector3 normal; }
    public static class Physics
    {
        public static bool Cover;
        public static bool Raycast(Vector3 from, Vector3 direction, out RaycastHit hit, float distance, int mask, QueryTriggerInteraction query)
        {
            hit = new RaycastHit { normal = Vector3.right };
            return Cover;
        }
        public static bool Raycast(Vector3 from, Vector3 direction, float distance, int mask, QueryTriggerInteraction query)
            => Cover;
    }
}
namespace UnityEngine.AI
{
    public struct NavMeshHit { public Vector3 position; }
    public enum NavMeshPathStatus { PathComplete }
    public class NavMeshPath { public NavMeshPathStatus status; }
    public static class NavMesh
    {
        public const int AllAreas = -1;
        public static bool SamplePosition(Vector3 point, out NavMeshHit hit, float radius, int mask)
        {
            hit = new NavMeshHit { position = point };
            return true;
        }
        public static bool CalculatePath(Vector3 from, Vector3 to, int mask, NavMeshPath path) => true;
    }
}
namespace EFT.HealthSystem
{
    public enum EDamageEffectType { DestroyedPart, Fracture, HeavyBleeding, LightBleeding }
    public enum EStimulatorBuffType { HealthRate, RemoveAllBloodLosses, Other }
    public interface IHeavyBleeding { }
    public interface ILightBleeding { }
    public interface IFracture { }
    public class Health
    {
        public bool IsAlive = true;
        public (float Current, float Maximum)[] Parts = Enumerable.Repeat((50f,50f),7).ToArray();
        public HashSet<(Type,EBodyPart)> Effects = new();
        public bool Refuse;
        public object FindActiveEffect<T>(EBodyPart? part = null) =>
            Effects.Any(e => e.Item1 == typeof(T) && (part == null || e.Item2 == part)) ? this : null;
        public bool IsBodyPartDestroyed(EBodyPart p) => Parts[(int)p].Current == 0;
        public (float Current,float Maximum) GetBodyPartHealth(EBodyPart p, bool _) => Parts[(int)p];
        public bool CanApplyItem(Meds item, EBodyPart p) => !Refuse;
    }
}
namespace EFT.InventoryLogic
{
    public class Effects
    {
        public Dictionary<EDamageEffectType, CostSpec> DamageEffects = new();
        public string StimulatorBuffs = "";
        public List<Buff> BuffSettings = new();
    }
    public record Buff(EStimulatorBuffType BuffType, float Duration, float Value, float Chance = 1, float Delay = 0);
    public record CostSpec(float Cost);
    public record Kit(float HpResource, float HpResourceRate);
    public class Meds : Il2CppObjectBase { public string TemplateId = "test"; public Kit MedKitComponent; public int StackObjectsCount = 1; public Effects HealthEffectsComponent = new(); }
    public class Stimulator : Meds { }
    public class Inventory
    {
        public List<Meds> Items = new();
        public int Scans;
        public void GetAcceptableItemsNonAlloc<T>(int[] slots, IList<T> target) where T : Meds
        {
            if (target.Count != 0) throw new Exception("Stale items");
            Scans++;
            foreach (var item in Items.OfType<T>()) target.Add(item);
        }
    }
}
namespace EFT
{
    public class Hands { public bool IsHandsProcessing() => false; }
    public class Player { public Health HealthController = new(); public Inventory InventoryController = new(); public Hands HandsController = new(); public Vector3 Velocity; }
    public class MedAction
    {
        public bool Ready = true, Using;
        public bool CanUseByTime() => Ready;
        public bool CanUseNow() => Ready;
        public float _nextPosibleUseTime;
        public Meds CurUsingMeds, _stimulator;
        public EBodyPart _bodyPartToHeal;
        public int Calls;
        public void TryApplyToCurrentPart(Il2CppSystem.Nullable<int> amount) { ArgumentNullException.ThrowIfNull(amount); Calls++; }
        public void ApplyToCurrentPart() { Calls++; Using = true; }
        public void TryApply(bool _, Il2CppSystem.Nullable<int> amount) { ArgumentNullException.ThrowIfNull(amount); Calls++; Using = true; }
    }
    public class Node
    {
        public Node FileSettings => this; public Node Mind => this;
        public bool CAN_USE_MEDS = true, Using, IsVisible, Shooting, IsUnderFire, Reloading, ThrowindNow, Interacting;
        public bool HaveSeen;
        public float TimeLastSeenReal;
        public Vector3 EnemyLastPositionReal;
        public Node GoalEnemy; public Node Reload => this; public Node Grenades => this;
        public MedAction FirstAid = new(), SurgicalKit = new(), Stimulators = new();
    }
    public class LookSensor { public Vector3 HeadPoint = Vector3.up; }
    public class Bot
    {
        public Node Settings = new(), Medecine = new(), Memory = new(), ShootData = new(), WeaponManager = new(), DoorOpener = new();
        public LookSensor LookSensor = new();
        public float Pose = 1f;
        public void SetPose(float pose) => Pose = pose;
    }
}
namespace Orbit.Entities
{
    public enum ObjectiveStatus { Moving, Extracting }
    public class Objective { public ObjectiveStatus Status; }
    public class Loot { public bool LootTaskRunning, CanEnterGhost = true; }
    public class Grenades { public bool Armed(float _) => false; }
    public enum MovementStatus { Stopped, Moving, Failed }
    public class Movement { public int PathRevision; public MovementStatus Status; }
    public class Agent
    {
        public bool IsActive = true, IsDormant, SoloExtractIsEmergency;
        public Bot Bot = new();
        public Player Player = new();
        public Objective Objective = new();
        public Grenades GrenadeInterruptions;
        public Loot LootHandler;
        public Vector3 Position;
        public Movement Movement = new();
        internal PatrolMedicalCare PatrolCare = new();
    }
}
namespace Orbit.Looting { internal static class MedicalLootReserve { internal static readonly int[] Carried = {1,2,3}; } }
namespace Orbit.Core { internal class OrbitManager { internal WaypointSystem WaypointSystem = new(); } }
namespace Orbit.Navigation
{
    public enum CoverCategory { Hard, Soft }
    public record struct CoverPoint(Vector3 Position, CoverCategory Category);
    internal static class AmbushCoverProbe
    {
        internal static bool Geometry(Vector3 origin, int heading, out CoverPoint cover, float radius)
        { cover = default; return false; }
    }
}
namespace Orbit.Helpers
{
    internal static class NavMeshCompat
    {
        internal static bool Raycast(Vector3 from, Vector3 to, out NavMeshHit hit, int mask)
        { hit = default; return false; }
    }
}
namespace Orbit.Systems
{
    internal static class GhostBodyTransition { internal static bool Busy(Player _) => false; }
    internal class WaypointSystem { internal void CollectTravelCover(Vector3 origin, List<CoverPoint> covers) { } }
    internal class MovementSystem
    {
        internal static void StopForPatrolSurgery(Agent agent) => agent.Movement.Status = MovementStatus.Stopped;
        internal void MoveToByPath(Agent agent, Vector3 to)
        {
            agent.Movement.PathRevision++;
            agent.Movement.Status = MovementStatus.Moving;
        }
    }
}
namespace Orbit { internal static class Log { internal static void Debug(string _) { } } }
