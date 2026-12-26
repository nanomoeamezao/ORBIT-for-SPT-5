using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Interactive;
using Il2CppInterop.Runtime;
using HarmonyLib;
using Orbit.Api;
using Orbit.Core;
using Orbit.Entities;
using Orbit.Navigation;
using Orbit.Systems;
using Orbit.Tasks.Actions;
using UnityEngine;
using UnityEngine.AI;

namespace OrbitObserver;

internal sealed class BotTrial(BotTrial.Spec spec, string map, string profile, Action<string, object> emit)
{
    internal sealed record Point(float x, float y, float z)
    {
        internal Vector3 Position => new(x, y, z);
        internal bool Finite => float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z);
    }

    internal sealed record Spec(string target, string origin, string direction, string state, Point[] corners);

    private delegate bool MineCrossing(Vector3 start, Vector3[] path, out string mine);

    private const string Source = "ORBIT observer trial";
    private const float StartTolerance = .8f;
    private const float FloorTolerance = .65f;
    private static BotTrial active;
    private static Func<WaypointSystem, Agent, Waypoint, bool> canUseExfil;
    private static Action<Agent> stopExfilApproach;
    private static MineCrossing blocksMine;
    private Vector3[] route, checkpoints;
    private BorderZone[] zones;
    private IEnumerator<bool> safety;
    private OrbitManager manager;
    private GameWorld world;
    private Agent agent;
    private Squad squad;
    private Waypoint target;
    private ExfiltrationPoint exfil;
    private WorldInteractiveObject gate;
    private Collider trigger;
    private BotOwner bot;
    private nint botPointer, playerPointer;
    private Action<BotOwner> onLeave;
    private long settleUntil, waitUntil, sampleAfter, stageUntil, deadline, lastSample, lastProgress;
    private int checkpoint, trialFrame;
    private Vector3 previous;
    private float travelled, best = float.PositiveInfinity;
    private bool staged, scoring, sleepBlocked, done, departure, leave, removalReturned, inside, removed;

    internal static void Install(Harmony harmony, Spec spec, string map, string profile, Action<string, object> emit)
    {
        var privateRoot = Environment.GetEnvironmentVariable("ORBIT_NAV_TEST_ROOT");
        var root = Path.GetFullPath(Path.Combine(BepInEx.Paths.BepInExRootPath, ".."));
        var requestPath = Environment.GetEnvironmentVariable("ORBIT_NAV_RUN_REQUEST");
        if (string.IsNullOrEmpty(privateRoot) || !Path.IsPathFullyQualified(privateRoot)
            || !string.Equals(root, Path.Combine(privateRoot, "runtime"), StringComparison.OrdinalIgnoreCase)
            || requestPath == null || !Path.GetFullPath(requestPath).StartsWith(
                Path.Combine(privateRoot, "work") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(Path.Combine(root, "NavTest", "ready")) || profile != "SAINTest")
            return;

        var trial = new BotTrial(spec, map, profile, emit);
        if (spec.target?.StartsWith("exit:", StringComparison.Ordinal) != true
            || spec.direction != "forward" || spec.state != nameof(EExfiltrationStatus.RegularMode))
        {
            trial.Finish("unsupported_target_or_state");
            return;
        }
        if (string.IsNullOrWhiteSpace(spec.origin) || spec.corners is not { Length: >= 2 and <= 128 }
            || spec.corners.Any(p => p == null || !p.Finite))
        {
            trial.Finish("invalid_route");
            return;
        }

        trial.route = spec.corners.Select(p => p.Position).ToArray();
        var length = 0f;
        var points = new List<Vector3>();
        for (var i = 1; i < trial.route.Length; i++)
        {
            var from = trial.route[i - 1];
            var to = trial.route[i];
            length += Vector3.Distance(from, to);
            if (length > 450f) break;
            var count = Mathf.CeilToInt(Vector3.Distance(from, to) / 2f);
            for (var step = 1; step <= count; step++)
                points.Add(Vector3.Lerp(from, to, (float)step / count));
        }
        if (length is < 4f or > 450f || points.Count < 2)
        {
            trial.Finish("invalid_route");
            return;
        }
        trial.checkpoints = points.ToArray();

        try
        {
            canUseExfil = AccessTools.Method(typeof(WaypointSystem), "CanUseExfil")
                .CreateDelegate<Func<WaypointSystem, Agent, Waypoint, bool>>();
            stopExfilApproach = AccessTools.Method(typeof(MovementSystem), "StopExfilApproach")
                .CreateDelegate<Action<Agent>>();
            var mineSafety = typeof(Waypoint).Assembly.GetType("Orbit.Navigation.DirectionalMineSafety", throwOnError: true);
            blocksMine = AccessTools.Method(mineSafety, "Blocks").CreateDelegate<MineCrossing>();
            var teleports = typeof(Player).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Concat(typeof(LocalPlayer).GetMethods(BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(m => m.Name == nameof(Player.Teleport) && !m.IsAbstract).Distinct().ToArray();
            if (teleports.Length == 0) throw new MissingMethodException(nameof(Player), nameof(Player.Teleport));
            Patch(AccessTools.Method(typeof(OrbitManager), nameof(OrbitManager.Update)), nameof(Before), nameof(After));
            Patch(AccessTools.Method(typeof(OrbitManager), nameof(OrbitManager.Dispose)), nameof(Dispose));
            Patch(AccessTools.Method(typeof(MovementSystem), "RescueTeleportToConnectedPoint"), nameof(Rescue));
            Patch(AccessTools.Method(typeof(MovementSystem), "RescueTeleportNearSquadmate"), nameof(Rescue));
            Patch(AccessTools.Method(typeof(ExtractAction), "DespawnAgent"), nameof(Departing), nameof(Departed));
            foreach (var method in teleports) Patch(method, nameof(Teleport));
            active = trial;
        }
        catch (Exception e) { trial.Finish("unsupported_hooks", e.GetType().Name); }

        void Patch(MethodInfo method, string prefix, string postfix = null) =>
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(BotTrial), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(BotTrial), postfix));
    }

    private static void Before(OrbitManager __instance) => Run(t => t.Tick(__instance, true));

    private static void After(OrbitManager __instance) => Run(t => t.Tick(__instance, false));

    private static void Dispose(OrbitManager __instance) => Run(t =>
    {
        if (t.manager == null || ReferenceEquals(t.manager, __instance)) t.Finish("world_disposed");
    });

    private static void Run(Action<BotTrial> update)
    {
        if (active is not { done: false } trial) return;
        try { update(trial); }
        catch (Exception e) { trial.Finish("trial_error", e.GetType().Name); }
    }

    private void Tick(OrbitManager currentManager, bool before)
    {
        var now = Environment.TickCount64;
        var liveWorld = Singleton<GameWorld>.Instance;
        if (manager == null)
        {
            if (!before || liveWorld?.MainPlayer?.HealthController is not { IsAlive: true }
                || !string.Equals(liveWorld.LocationId, map, StringComparison.OrdinalIgnoreCase)
                || liveWorld.MainPlayer.Profile?.Nickname != profile) return;
            world = liveWorld;
            manager = currentManager;
            settleUntil = now + 3000;
            safety = RouteSafety().GetEnumerator();
        }
        if (liveWorld == null || liveWorld.Pointer != world.Pointer || !ReferenceEquals(manager, currentManager)
            || liveWorld.MainPlayer?.HealthController is not { IsAlive: true })
        { Finish("world_changed"); return; }

        if (agent == null)
        {
            if (!before) Select(now);
            return;
        }

        if (departure)
        {
            removed = removalReturned && !manager.AgentData.Entities.Values.Any(a => ReferenceEquals(a, agent))
                && !world.AllAlivePlayersList.Any(p => p != null && p.Pointer == playerPointer);
            if (leave && removed) Finish("extracted");
            else if (now >= deadline) Finish("departure_unconfirmed");
            return;
        }

        if (agent.Player == null || agent.Player.HealthController?.IsAlive != true || bot == null || bot.IsDead)
        { Finish("dead_or_despawned"); return; }
        if (!OwnsBot(agent) || !ReferenceEquals(agent.Squad, squad) || squad.Size != 1
            || !manager.AgentData.Entities.Values.Any(a => ReferenceEquals(a, agent)))
        { Finish("control_lost"); return; }
        if (!ExitReady() || !canUseExfil(manager.WaypointSystem, agent, target))
        { Finish("exit_state_changed"); return; }

        if (!scoring)
        {
            if (now >= stageUntil) { Finish("stage_unconfirmed"); return; }
            if (!before || Time.frameCount <= trialFrame || !CanStart(agent.Player.Position)) return;
            agent.SoloExtractTarget = target;
            agent.SoloExtractRequested = true;
            agent.SoloExtractReason = Source;
            agent.Objective.Location = target;
            agent.Objective.SplinterParent = null;
            agent.Objective.ArrivalPath = null;
            agent.Objective.ExfilOutsideTriggerSince = -1f;
            agent.Objective.Status = ObjectiveStatus.None;
            agent.Objective.DispatchTime = Time.time;
            previous = agent.Player.Position;
            lastSample = lastProgress = now;
            deadline = now + 90000;
            scoring = true;
            emit("bot_trial_start", new { spec.target, spec.origin, spec.direction, spec.state, agent.Id, staged, at = At(previous) });
            return;
        }

        if (agent.Objective.Location != target || agent.SoloExtractTarget != target || agent.SoloExtractReason != Source)
        { Finish("objective_changed"); return; }
        if (agent.Objective.Status == ObjectiveStatus.Failed)
        { Finish("route_failed"); return; }
        if (now >= deadline) { Finish("timeout"); return; }
        if (before) GuardNextStep();
        else Sample(now);
    }

    private void Select(long now)
    {
        if (now < settleUntil || waitUntil == 0 && !manager.AgentData.Entities.Values.Any()) return;
        if (waitUntil == 0) waitUntil = now + 60000;
        zones ??= UnityEngine.Object.FindObjectsOfType<BorderZone>();
        if (now >= waitUntil)
        {
            if (exfil != null)
                emit("bot_trial_access", new { state = exfil.Status.ToString(), exfil.enabled,
                    active = exfil.gameObject.activeInHierarchy, volume = trigger != null && trigger.enabled,
                    is_trigger = trigger != null && trigger.isTrigger, gate = gate == null ? null : gate.DoorState.ToString() });
            Finish(target == null ? "exit_not_registered" : !ExitReady() ? "exit_state_unavailable" : "no_eligible_bot_at_start");
            return;
        }
        if (target == null || safety == null)
        {
            if (now < sampleAfter) return;
            sampleAfter = now + 500;
        }
        if (target == null)
        {
            var matches = manager.WaypointSystem.Cells.Cast<Cell>().SelectMany(cell => cell.Waypoints)
                .Where(point => point.Category == WaypointCategory.Exfil && point.Target is ExfiltrationPoint exit
                    && ExitKey(exit) == spec.target).Distinct().Take(2).ToArray();
            if (matches.Length > 1) { Finish("ambiguous_exit"); return; }
            if (matches.Length == 0) return;
            target = matches[0];
            exfil = (ExfiltrationPoint)target.Target;
            trigger = exfil._collider;
            if (trigger == null) trigger = exfil.GetComponent<Collider>();
            gate = AccessTools.Field(typeof(Waypoint), "ExfilGate")?.GetValue(target) as WorldInteractiveObject;
        }
        if (exfil.Settings?.ExfiltrationType != EExfiltrationType.Individual || HasUnsupportedRequirement(exfil))
        { Finish("unsupported_exit_requirements"); return; }
        if (!ExitReady()) return;
        if (!InTrigger(route[^1]) || InTrigger(route[0]))
        { Finish("route_does_not_enter_trigger"); return; }
        if (safety != null)
        {
            for (var i = 0; i < 16; i++)
            {
                if (!safety.MoveNext()) { safety.Dispose(); safety = null; break; }
                if (!safety.Current) { Finish("unsafe_or_blocked_recorded_route"); return; }
            }
            if (safety != null) return;
        }

        var start = route[0];
        foreach (var candidate in manager.AgentData.Entities.Values
            .Where(a => OwnsBot(a) && a.Squad is { Size: 1, ExtractRequested: false, SainResolutionPending: false }
                && ReferenceEquals(a.Squad.Leader, a) && !a.SoloExtractRequested
                && a.Objective.Status is not (ObjectiveStatus.Looting or ObjectiveStatus.Extracting)
                && Time.time >= a.PostCombatHoldUntil && canUseExfil(manager.WaypointSystem, a, target)
                && !OrbitBotControl.IsBotSleepBlocked(a.Bot))
            .OrderBy(a => (a.Player.Position - start).sqrMagnitude).Take(4))
        {
            var from = candidate.Player.Position;
            if (!candidate.Player.MovementContext.IsGrounded || !StageSafe(candidate, start)) continue;
            if (!OrbitBotControl.SetBotSleepAllowed(candidate.Bot, false, Source)) continue;
            sleepBlocked = true;
            agent = candidate;
            squad = candidate.Squad;
            bot = candidate.Bot;
            botPointer = bot.Pointer;
            playerPointer = agent.Player.Pointer;
            onLeave = owner =>
            {
                if (owner?.Pointer == botPointer && departure) leave = true;
            };
            bot.LeaveData.OnLeave += onLeave;
            trialFrame = Time.frameCount;
            stageUntil = now + 3000;
            staged = !CanStart(from);
            emit("bot_trial_stage", new { agent.Id, staged, from = At(from), to = At(start) });
            if (staged) bot.BotsController.DevelopmentTeleportBot(bot, start);
            return;
        }
    }

    private bool CanStart(Vector3 position) => agent.Player.MovementContext.IsGrounded
        && (position - route[0]).sqrMagnitude <= StartTolerance * StartTolerance && SafeFloor(position);

    private bool StageSafe(Agent candidate, Vector3 to)
    {
        foreach (var player in world.AllAlivePlayersList)
            if (player != null && player.Pointer != candidate.Player.Pointer && (player.Position - to).sqrMagnitude < 9f)
                return false;
        return SafeFloor(to) && NavMesh.SamplePosition(to, out var hit, .45f, NavMesh.AllAreas)
            && (to - hit.position).sqrMagnitude <= .2025f
            && !Physics.CheckCapsule(to + Vector3.up * .55f, to + Vector3.up * 1.5f,
                .25f, Geometry, QueryTriggerInteraction.Ignore);
    }

    private bool RejectRoute(int segment, string reason, Vector3 point, string obstacle = null)
    {
        emit("bot_trial_obstruction", new { spec.target, spec.origin, segment, reason, obstacle, at = At(point),
            from = At(route[Math.Max(0, segment - 1)]), to = At(route[segment]) });
        return false;
    }

    private bool RouteFloor(int segment, Vector3 point) => SafeFloor(point)
        || RejectRoute(segment, DangerZones.IsInside(point) ? "danger_zone" : "unsupported_floor", point);

    private bool SegmentClear(int segment)
    {
        var from = route[segment - 1];
        var to = route[segment];
        var delta = to - from;
        var corridor = new Bounds(from, Vector3.zero);
        corridor.Encapsulate(to);
        corridor.Expand(new Vector3(.6f, 2f, .6f));
        var border = zones.FirstOrDefault(zone => zone != null && zone.enabled && zone.Collider is { } volume
            && volume != null && volume.enabled && volume.bounds.Intersects(corridor));
        if (border != null) return RejectRoute(segment, "border_bounds", from, border.name);
        if (blocksMine(from, [to], out var mine)) return RejectRoute(segment, "mine", from, mine);
        if (delta.sqrMagnitude > .0001f && Physics.CapsuleCast(from + Vector3.up * .55f, from + Vector3.up * 1.5f,
            .25f, delta.normalized, out var hit, delta.magnitude, Geometry, QueryTriggerInteraction.Ignore))
            return RejectRoute(segment, "clearance", hit.point, hit.collider?.name);
        return true;
    }

    private IEnumerable<bool> RouteSafety()
    {
        yield return RouteFloor(0, route[0]);
        for (var i = 1; i < route.Length; i++)
        {
            var from = route[i - 1];
            var to = route[i];
            if (!SegmentClear(i))
            { yield return false; yield break; }
            var steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / .4f));
            for (var j = 1; j <= steps; j++)
                yield return RouteFloor(i, Vector3.Lerp(from, to, (float)j / steps));
        }
    }

    private void GuardNextStep()
    {
        var movement = agent.Movement;
        if (movement.Path is not { Length: > 0 } path || movement.CurrentCorner >= path.Length) return;
        var feet = agent.Player.Position;
        var delta = path[Math.Max(0, movement.CurrentCorner)] - feet;
        var ahead = feet + delta.normalized * Math.Min(delta.magnitude, .75f);
        if (DangerZones.IsInside(feet) || DangerZones.IsInside(ahead)) Finish("hazard");
    }

    private void Sample(long now)
    {
        var at = agent.Player.Position;
        var moved = Vector3.Distance(at, previous);
        if (moved > Math.Clamp((now - lastSample) * .009f + .5f, .8f, 2.4f))
        { Finish("discontinuity"); return; }
        if (DangerZones.IsInside(at)) { Finish("hazard"); return; }
        travelled += moved;
        previous = at;
        lastSample = now;
        if (checkpoint < checkpoints.Length)
        {
            var next = checkpoints[checkpoint];
            var distance = Vector3.Distance(next, at);
            if (Near(at, next))
            {
                checkpoint++;
                best = float.PositiveInfinity;
                lastProgress = now;
                emit("bot_trial_checkpoint", new { spec.target, spec.origin, agent.Id, checkpoint, at = At(at) });
            }
            else
            {
                var start = checkpoint == 0 ? route[0] : checkpoints[checkpoint - 1];
                var delta = next - start;
                var projected = start + delta * Mathf.Clamp01(Vector3.Dot(at - start, delta) / Math.Max(.0001f, delta.sqrMagnitude));
                if ((projected - at).sqrMagnitude > 3.24f) { Finish("off_recorded_route"); return; }
                if (distance + .15f < best) { best = distance; lastProgress = now; }
                if (now - lastProgress > 8000) { Finish("stuck"); return; }
            }
        }
        inside = InTrigger(at) && Mathf.Abs(at.y - route[^1].y) <= FloorTolerance && agent.Player.MovementContext.IsGrounded;
        if (agent.Objective.Status == ObjectiveStatus.Extracting && !inside)
        {
            emit("bot_trial_arrival", new { spec.target, spec.origin, at = At(at), end = At(route[^1]),
                in_bounds = trigger.bounds.Contains(at), closest = At(trigger.ClosestPoint(at)),
                height_delta = at.y - route[^1].y, grounded = agent.Player.MovementContext.IsGrounded });
            Finish("outside_trigger_or_wrong_floor");
        }
    }

    private static bool Rescue(Agent agent)
    {
        if (active is not { done: false, scoring: true } trial || !ReferenceEquals(trial.agent, agent)) return true;
        Run(t => t.Finish("rescue_requested"));
        return false;
    }

    private static void Teleport(Player __instance)
    {
        if (active is { done: false, scoring: true } trial && __instance.Pointer == trial.playerPointer)
            Run(t => t.Finish("teleport"));
    }

    private static bool Departing(Agent agent, bool recoverNoBackpack, bool preserveApproach)
    {
        if (active is not { done: false, scoring: true } trial || !ReferenceEquals(trial.agent, agent)) return true;
        Run(t =>
        {
            if (recoverNoBackpack || preserveApproach) { t.Finish("forced_removal"); return; }
            if (!OwnsBot(agent) || !t.ExitReady() || agent.Objective.Location != t.target
                || !canUseExfil(t.manager.WaypointSystem, agent, t.target))
            { t.Finish("departure_ineligible"); return; }
            t.Sample(Environment.TickCount64);
            if (t.done) return;
            if (!t.inside || t.checkpoint != t.checkpoints.Length || t.travelled < 2f)
            { t.Finish("walk_unconfirmed"); return; }
            t.departure = true;
        });
        return trial.departure && !trial.done;
    }

    private static void Departed(Agent agent, bool __result)
    {
        if (active is { done: false, departure: true } trial && ReferenceEquals(trial.agent, agent))
        {
            trial.removalReturned = __result;
            if (!__result) Run(t => t.Finish("removal_failed"));
        }
    }

    private void Finish(string status, string error = null)
    {
        if (done) return;
        done = true;
        safety?.Dispose();
        if (agent != null)
        {
            try
            {
                if (bot != null && bot.LeaveData != null && onLeave != null) bot.LeaveData.OnLeave -= onLeave;
                if (agent.SoloExtractReason == Source)
                {
                    agent.SoloExtractReason = null;
                    agent.SoloExtractRequested = false;
                    agent.SoloExtractTarget = null;
                    if (agent.Objective.Location == target)
                    {
                        agent.Objective.Location = null;
                        agent.Objective.Status = ObjectiveStatus.None;
                        if (!removed && OwnsBot(agent)) stopExfilApproach(agent);
                    }
                }
            }
            catch (Exception e) { error ??= e.GetType().Name; }
            try
            {
                if (sleepBlocked && bot != null) OrbitBotControl.SetBotSleepAllowed(bot, true, Source);
            }
            catch (Exception e) { error ??= e.GetType().Name; }
        }
        emit("bot_trial", new { spec.target, spec.origin, spec.direction, spec.state, status, id = agent?.Id, staged,
            checkpoints = checkpoint, required_checkpoints = checkpoints?.Length, walked_distance = travelled,
            trigger_inside = inside, leave, removed, at = scoring ? At(previous) : null, error });
    }

    private bool ExitReady() => exfil != null && exfil.enabled && exfil.gameObject.activeInHierarchy
        && exfil.Status == EExfiltrationStatus.RegularMode && trigger != null && trigger.enabled
        && trigger.bounds.size.sqrMagnitude > .001f
        && (gate == null || gate.DoorState == EDoorState.Open);

    private bool InTrigger(Vector3 at) => trigger.bounds.Contains(at) && (trigger.ClosestPoint(at) - at).sqrMagnitude <= .0001f;

    private static bool HasUnsupportedRequirement(ExfiltrationPoint exit)
    {
        if (exit.Requirements == null) return false;
        foreach (var requirement in exit.Requirements)
            if (requirement != null && requirement.Requirement != ERequirementState.WorldEvent) return true;
        return false;
    }

    private static bool OwnsBot(Agent candidate) => candidate is { IsActive: true, IsDormant: false }
        && candidate.Player?.HealthController is { IsAlive: true }
        && candidate.Bot is { BotState: EBotState.Active, IsDead: false }
        && candidate.Bot.LeaveData != null && candidate.Bot.Memory is { HaveEnemy: false, IsUnderFire: false }
        && candidate.Bot.Brain?.BaseBrain?.CurLayerInfo?.Name() == "OrbitBrainLayer";

    private static int Geometry => LayersMaskController.HighPolyWithTerrainMask | (1 << LayersMaskController.DoorLayer);

    private static bool SafeFloor(Vector3 position) => !DangerZones.IsInside(position)
        && Physics.Raycast(position + Vector3.up * .45f, Vector3.down, out _, .85f, Geometry, QueryTriggerInteraction.Ignore);

    private static bool Near(Vector3 at, Vector3 goal)
    {
        var delta = at - goal;
        return delta.x * delta.x + delta.z * delta.z <= 1.21f && Mathf.Abs(delta.y) <= FloorTolerance;
    }

    private static Point At(Vector3 at) => new(at.x, at.y, at.z);

    private static string ExitKey(ExfiltrationPoint exit)
    {
        var point = exit.transform.position;
        var key = FormattableString.Invariant($"exit:{exit.Settings?.Name ?? exit.name}@{point.x:F2},{point.y:F2},{point.z:F2}");
        if (exit.TryCast<SharedExfiltrationPoint>() != null) return key + "#shared";
        return exit.TryCast<ScavExfiltrationPoint>() != null ? key + "#scav" : key;
    }
}
