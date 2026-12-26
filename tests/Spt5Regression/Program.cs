using Orbit;
using Orbit.Brain;
using Orbit.Core;
using Orbit.Entities;
using Orbit.Interop;
using Orbit.Navigation;
using Orbit.Sain;
using Orbit.Systems;
using Orbit.Tasks.Strategies;
using SAIN.Components;
using SAIN.Models.Preset.Personalities;
using UnityEngine;
using UnityEngine.AI;

var failed = 0;
var passed = 0;

void Run(string name, Action test)
{
    try
    {
        test();
        passed++;
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception exception)
    {
        failed++;
        Console.WriteLine($"FAIL {name} | {exception.Message}");
    }
}

static void Require(bool condition, string reason)
{
    if (!condition) throw new InvalidOperationException(reason);
}

static AICoreLayer<BotLogicDecision> Layer(string name, int priority) => new(name, priority);

static Agent Bot(float x = 0, float z = 0)
{
    var agent = new Agent { IsActive = true };
    agent.Bot.Profile = new("regression");
    agent.Bot.Position = new(x, 0, z);
    return agent;
}

static (Agent Agent, OrbitBrainLayer Patrol, BaseBrain Brain) Patrol(Action<Agent> beforeOrbit = null)
{
    Plugin.SainLoaded = true;
    Plugin.TacticalHandoff = PatrolHandoff.Bind(false, typeof(NoHandoffApi));
    Time.time = 0;
    var agent = Bot();
    OrbitSingleton<BotRoster>.Create(new(agent));
    beforeOrbit?.Invoke(agent);
    var patrol = new OrbitBrainLayer(agent);
    var brain = agent.Bot.Brain.BaseBrain;
    brain.Select(Layer("OrbitBrainLayer", 19));
    return (agent, patrol, brain);
}

foreach (var (name, priority) in new[] { ("SAIN : Combat Layer", 20), ("SAIN : Squad Layer", 22) })
{
    Run($"{name} protects the whole squad from late Ghost admission", () =>
    {
        var (agent, _, brain) = Patrol();
        var squad = new Squad();
        squad.Members.Add(Bot());
        squad.Members.Add(agent);
        brain.Select(Layer(name, priority));
        new DormancySystem().EnterGhost(squad);
        Require(squad.Members.All(member => !member.IsDormant), "selected owner must keep every member awake");
    });

    Run($"{name} owns movement while selected", () =>
    {
        var (agent, _, brain) = Patrol();
        var stops = agent.Bot.Mover.Stops;
        brain.Select(Layer(name, priority));
        agent.Bot.Mover.FindBetterPosition(agent.Position, out _);
        Require(!agent.IsActive && agent.Bot.Mover.NativeFallbacks == 1 && agent.Bot.Mover.Stops == stops,
            "ORBIT intercepted SAIN movement or stopped its mover");
    });
}

foreach (var supportNearby in new[] { true, false })
{
    Run($"first native relink after SAIN yields stays local (supported landing={supportNearby})", () =>
    {
        var (agent, _, brain) = Patrol(bot =>
        {
            string previous = null;
            bot.Bot.Brain.BaseBrain.OnLayerChangedTo += layer =>
            {
                if (previous == "SAIN : Squad Layer" && layer.Name() == "AvoidDanger")
                {
                    var mover = bot.Bot.Mover;
                    var position = bot.Position;
                    mover._lastGoodCastPoint = mover._prevSuccessLinkedFrom = mover._prevLinkPos = mover.PositionOnWayInner = position;
                    mover._lastGoodCastPointTime = Time.time;
                    mover._prevPosLinkedTime = 0f;
                    mover.SetPlayerToNavMesh(position, Vector3.zero, out _);
                }
                previous = layer.Name();
            };
        });
        var mover = agent.Bot.Mover;
        brain.Select(Layer("SAIN : Squad Layer", 22));
        mover._prevOffsetGoodCasted = new(100, 0, 0);
        mover._prevOffsetGoodCastedTime = Time.time;
        mover.SupportedLanding = supportNearby ? new Vector3(1, 0, 0) : null;
        brain.Select(Layer("AvoidDanger", 45));
        Require(agent.Position == (supportNearby ? new Vector3(1, 0, 0) : Vector3.zero),
            "the first relink reused a stale anchor or skipped a supported local landing");
        Require(mover.NativeFallbacks == 0, "native relink searched for its distant fallback");
        mover.FindBetterPosition(agent.Position, out _);
        Require(mover.NativeFallbacks == (supportNearby ? 1 : 0),
            "native recovery was not released on success or released before support was found");
    });
}

Run("peaceful squad regroup resumes patrol after it yields at default priorities", () =>
{
    var (agent, patrol, brain) = Patrol();
    brain.Select(Layer("SAIN : Squad Layer", 22));
    Time.time = 2;
    Require(!patrol.IsActive(), "combat recovery wait must keep the previous route paused");
    Time.time = 18;
    Require(patrol.IsActive(), "cached squad selection blocked patrol after the higher layer yielded");
    brain.Select(Layer("OrbitBrainLayer", 19));
    Require(agent.IsActive, "patrol never reclaimed the bot");
});

Run("stale previous-layer notification cannot revoke active patrol", () =>
{
    var (agent, _, brain) = Patrol();
    brain.Notify(Layer("SAIN : Squad Layer", 22));
    Require(agent.IsActive && !agent.Stuck.Recovery.HandoffPending, "old event superseded the selected layer");
});

Run("stale ORBIT notification still releases movement to the selected SAIN owner once", () =>
{
    var (agent, _, brain) = Patrol();
    var previous = brain.CurLayerInfo;
    brain.CurLayerInfo = Layer("SAIN : Squad Layer", 22);
    agent.Bot.Mover.Pause = true;
    brain.Notify(previous);
    Require(!agent.IsActive && !agent.Bot.Mover.Pause, "the current SAIN owner was ignored");
    agent.Bot.Mover.Pause = true;
    brain.Notify(previous);
    Require(agent.Bot.Mover.Pause, "a duplicate notification changed SAIN movement");
});

Run("missing optional SAIN capability keeps native handoff and danger checks", () =>
{
    var (agent, patrol, brain) = Patrol();
    Require(!Plugin.TacticalHandoff.Installed && Plugin.TacticalHandoff.For("regression") == HandoffCapabilities.None,
        "unexpected capabilities for local SAIN");
    brain.Select(Layer("AvoidDanger", 45));
    Require(!patrol.IsActive() && agent.Stuck.Recovery.HandoffPending, "danger or native recovery was skipped");
    Time.time = 4;
    agent.Bot.Memory.IsUnderFire = true;
    Require(!patrol.IsActive(), "live under-fire state was ignored after danger");
    agent.Bot.Memory.IsUnderFire = false;
    Require(patrol.IsActive(), "patrol did not resume after danger and under-fire resolved");
});

Run("without SAIN, native combat still requires both high priority and an enemy", () =>
{
    var (agent, _, brain) = Patrol();
    Plugin.SainLoaded = false;
    brain.Select(Layer("Native fight", 47));
    Require(!OrbitBrainLayer.InCombatLayer(agent.Bot), "stale native danger layer treated as combat");
    agent.Bot.Memory.GoalEnemy = new object();
    Require(OrbitBrainLayer.InCombatLayer(agent.Bot), "native combat failed to block Ghost admission");
    brain.Select(Layer("Native patrol", 30));
    Require(!OrbitBrainLayer.InCombatLayer(agent.Bot), "low-priority native layer was changed");
});

Run("managed SAIN manager yields the final Mixer personality through a native Unity wrapper", () =>
{
    var bot = Bot().Bot;
    var world = new EFT.GameWorld { Component = new object() };
    Comfort.Common.Singleton<EFT.GameWorld>.Instance = world;
    var manager = new BotManagerComponent { GameWorld = world };
    BotManagerComponent.Instance = manager;
    Require(SainPersonality.GetBrainName(bot) == null, "lookup should wait for bot publication");
    var info = new BotInfo { Personality = EPersonality.Rat };
    info.Personality = EPersonality.GigaChad;
    manager.Bots["assigned-sain-key"] = new BotComponent(new BotPlayer(bot.ProfileId), info);
    var selected = SainPersonality.GetBrainName(bot);
    Require(selected == "GigaChad" && SainPersonality.MapBrainToArchetype(selected) == PersonalityArchetype.VeryAggressive,
        "ORBIT failed to read the published Mixer assignment");
    Require(info.Personality == EPersonality.GigaChad, "ORBIT changed the SAIN assignment");
    Comfort.Common.Singleton<EFT.GameWorld>.Instance = new EFT.GameWorld();
    Require(SainPersonality.GetBrainName(bot) == null, "previous raid's static manager leaked into the next raid");
});

#if !REFERENCE
Run("SAIN managed path reports a stall even with the native mover stopped", () =>
{
    var (agent, _, brain) = Patrol();
    var world = new EFT.GameWorld();
    Comfort.Common.Singleton<EFT.GameWorld>.Instance = world;
    var manager = new BotManagerComponent { GameWorld = world };
    BotManagerComponent.Instance = manager;
    var mover = new ManagedMoverPort(new(new(20, 0, 0))) { Moving = true };
    manager.Bots["managed-sain-key"] = new BotComponent(new BotPlayer(agent.Bot.ProfileId), new()) { Mover = mover };
    brain.Select(Layer("SAIN : Squad Layer", 22));
    Log.Messages.Clear();
    var motion = new AwakeMotion();
    motion.ObserveSainMovement(agent);
    Time.time = 9.5f;
    motion.ObserveSainMovement(agent);
    Require(!Log.Messages.Any(message => message.Contains("SAIN MOVEMENT STALL")), "stall reported before ten seconds");
    Time.time = 10f;
    motion.ObserveSainMovement(agent);
    Require(Log.Messages.Any(message => message.Contains($"target={mover.ActivePath.Destination} managed=True"))
        && !agent.Bot.Mover.IsMoving && agent.Position == Vector3.zero,
        "the managed destination was missing or ORBIT changed SAIN movement");
    Log.Messages.Clear();
    mover.Moving = false;
    Time.time = 25f;
    motion.ObserveSainMovement(agent);
    Require(!Log.Messages.Any(message => message.Contains("SAIN MOVEMENT STALL")), "stopped managed path reported a stall");
});
#endif

static void Dispatch(GotoObjectiveStrategy strategy, WaypointSystem waypoints, Squad squad)
{
    Time.time = Math.Max(Time.time, squad.NextDispatchAttemptAt) + .02f;
    for (var frame = 0; frame < 100; frame++)
    {
        Time.frameCount++;
        Time.time += .02f;
        strategy.Dispatch(squad);
        if (!waypoints.DispatchPending(squad)) return;
    }
    throw new InvalidOperationException("waypoint search did not settle");
}

Run("normal scav dispatch reaches a neighbour before outward recovery", () =>
{
    var waypoints = new WaypointSystem();
    var squad = new Squad();
    squad.Members.Add(Bot(50, 50));
    var strategy = new GotoObjectiveStrategy(waypoints);
    var neighbour = waypoints.Add(1, new(40, 0, 50));
    waypoints.Add(2, new(20, 0, 50));
    Dispatch(strategy, waypoints, squad);
    Require(squad.Objective.Location == neighbour && !waypoints.Attempted.Contains(2), "ordinary patrol was rerouted");
});

Run("three failed local patrols permit one bounded outward search", () =>
{
    var waypoints = new WaypointSystem();
    var squad = new Squad();
    squad.Members.Add(Bot(50, 50));
    var strategy = new GotoObjectiveStrategy(waypoints);
    waypoints.Add(1, new(20, 0, 50));
    waypoints.Add(2, new(10, 0, 50));
    waypoints.Reachable = (point, _) => point.Id == 2;
    for (var miss = 0; miss < 5; miss++) Dispatch(strategy, waypoints, squad);
    Require(waypoints.VisitedCells.Count(cell => cell == new Vector2Int(2, 5)) == 1, "ring three was skipped or repeated");
    Require(!waypoints.VisitedCells.Contains(new(1, 5)), "fourth ring exceeded the outward limit");
    Require(squad.Objective.Location == null, "an inaccessible or out-of-range objective was assigned");
});

Run("3 m leader movement invalidates old failure verdicts and resumes dispatch", () =>
{
    var waypoints = new WaypointSystem();
    var squad = new Squad();
    squad.Members.Add(Bot(50, 50));
    var strategy = new GotoObjectiveStrategy(waypoints);
    var neighbour = waypoints.Add(1, new(40, 0, 50));
    waypoints.Reachable = (_, owner) => owner.Leader.Position.x >= 53;
    for (var miss = 0; miss < 4; miss++) Dispatch(strategy, waypoints, squad);
    squad.Leader.Bot.Position = new(52.99f, 0, 50);
    strategy.Dispatch(squad);
    Require(waypoints.CacheClears == 0, "movement below 3 m reset the failure origin");
    squad.Leader.Bot.Position = new(53, 0, 50);
    Dispatch(strategy, waypoints, squad);
    Require(waypoints.CacheClears == 1 && squad.Objective.Location == neighbour
        && squad.ConsecutiveDispatchFailures == 0, "3 m movement left the scav pinned to stale failed routes");
});

static Vector3 X(float value) => new(value, 0, 0);

static NavJob DriveJob(Vector3 start, Vector3 target, Action<int> perUpdate)
{
    var executor = new NavJobExecutor(1);
    var job = executor.Submit(start, target);
    for (var frame = 0; frame < 14 && !job.IsReady; frame++)
    {
        var before = NavMesh.Queries;
        executor.Update();
        perUpdate(NavMesh.Queries - before);
    }
    Require(job.IsReady, "bounded navigation did not settle");
    return job;
}

Run("long route retains verified walking direction and one query per navigation slot", () =>
{
    NavMesh.Route = (from, to) => (from.x, to.x) switch
    {
        (0, 30) => (NavMeshPathStatus.PathPartial, new[] { from, X(12) }),
        (30, 0) => (NavMeshPathStatus.PathComplete, new[] { from, X(20), X(10), to }),
        _ => (NavMeshPathStatus.PathComplete, new[] { from, to })
    };
    var job = DriveJob(X(0), X(30), queries => Require(queries <= 1, "stitch queries ran in the same slot"));
    Require(job.Status == NavMeshPathStatus.PathComplete && job.Path[0] == X(0) && job.Path[^1] == X(30),
        "verified long route did not finish in forward order");
});

Run("long one-way drop can continue only after verifying the forward leg", () =>
{
    NavMesh.Route = (from, to) => (from.x, to.x) switch
    {
        (0, 30) => (NavMeshPathStatus.PathPartial, new[] { from, X(12) }),
        (30, 0) => (NavMeshPathStatus.PathPartial, new[] { from, X(20) }),
        _ => (NavMeshPathStatus.PathComplete, new[] { from, to })
    };
    var job = DriveJob(X(0), X(30), n => Require(n <= 1, "forward continuation ran multiple queries in one slot"));
    Require(job.Status == NavMeshPathStatus.PathComplete && job.Path.Length == 3
            && job.Path[1] == X(12) && job.Path[^1] == X(30), "legal downhill route lost");
});

Run("a closing door invalidates the first leg before accepting the next", () =>
{
    NavMesh.Route = (from, to) => (from.x, to.x) switch
    {
        (0, 30) => (NavMeshPathStatus.PathPartial, new[] { from, X(12) }),
        (30, 0) => (NavMeshPathStatus.PathComplete, new[] { from, X(15), to }),
        _ => (NavMeshPathStatus.PathComplete, new[] { from, to })
    };
    int total = 0;
    var job = DriveJob(X(0), X(30), n =>
    {
        total += n;
        if (total == 3) Orbit.Api.OrbitDoorEvents.NavigationChanged();
    });
    Require(job.Status == NavMeshPathStatus.PathPartial && job.Path[^1] == X(12), "stale crossing accepted");
});

Run("a shifted corner on the far side of a thin wall cannot join two legs", () =>
{
    NavMesh.Route = (from, to) => (from.x, to.x) switch
    {
        (0, 30) => (NavMeshPathStatus.PathPartial, new[] { from, X(12) }),
        (30, 0) => (NavMeshPathStatus.PathComplete, new[] { from, X(15), to }),
        _ => (NavMeshPathStatus.PathComplete, new[] { X(from.x + .05f), to })
    };
    var job = DriveJob(X(0), X(30), _ => { });
    Require(job.Status == NavMeshPathStatus.PathPartial, "two unconnected forward legs were joined");
});

Run("blocked door preserves its original reachable endpoint", () =>
{
    NavMesh.Route = (from, to) => from.x < to.x
        ? (NavMeshPathStatus.PathPartial, new[] { from, X(12) })
        : (NavMeshPathStatus.PathPartial, new[] { from, X(13) });
    var job = DriveJob(X(0), X(30), _ => { });
    Require(job.Status == NavMeshPathStatus.PathPartial && job.Path[^1] == X(12), "door endpoint was crossed or lost");
});

Run("reverse search cannot invent an uphill crossing of a one-way drop", () =>
{
    NavMesh.Route = (from, to) => from.x > to.x
        ? (NavMeshPathStatus.PathComplete, new[] { from, X(20), X(10), to })
        : (NavMeshPathStatus.PathPartial, new[] { from, X(1) });
    var before = NavMesh.Queries;
    var uphill = DriveJob(X(0), X(30), _ => { });
    Require(uphill.Status == NavMeshPathStatus.PathPartial && uphill.Path[^1] == X(1), "uphill path crossed a drop");
    Require(NavMesh.Queries - before <= 11, "waypoint recovery exceeded its query cap");
    var downhill = DriveJob(X(30), X(0), _ => { });
    Require(downhill.Status == NavMeshPathStatus.PathComplete, "the usable direction was discarded");
});

#if !REFERENCE
Run("generated patrol candidates on islands are rejected, ordinary and unscored points stay usable", () =>
{
    NavMesh.OnMesh = _ => true;
    NavMesh.Route = (from, to) => from.x < 10 && to.x < 10
        ? (NavMeshPathStatus.PathComplete, new[] { from, to })
        : (NavMeshPathStatus.PathPartial, new[] { from, X(12) });
    var connectivity = new SyntheticPatrolConnectivity(new[] { X(0), X(3) });
    foreach (var _ in connectivity.Check(1, new(0, 0), X(2))) { }
    foreach (var _ in connectivity.Check(2, new(0, 0), X(28))) { }
    Require(connectivity.Allows(1) && !connectivity.Allows(2), "cell cache approved a disconnected point");
    Time.time += 31;
    NavMesh.Route = (from, to) => (NavMeshPathStatus.PathComplete, new[] { from, to });
    foreach (var _ in connectivity.Check(2, new(0, 0), X(28))) { }
    Require(connectivity.Allows(2), "reopened routes should make a generated point eligible again");

    NavMesh.OnMesh = _ => false;
    var unscored = new SyntheticPatrolConnectivity(new[] { X(0) });
    var before = NavMesh.Queries;
    foreach (var _ in unscored.Check(3, new(0, 0), X(2))) { }
    Require(unscored.Allows(3) && NavMesh.Queries == before, "missing anchors disabled ordinary local patrol");
});
#endif

Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;

sealed class NoHandoffApi;
sealed record ManagedPathPort(Vector3 Destination);
sealed record ManagedMoverPort(ManagedPathPort ActivePath)
{
    public bool Moving { get; set; }
}
