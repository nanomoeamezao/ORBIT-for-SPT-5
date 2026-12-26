using System.Text.Json;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using Orbit.Api;
using Orbit.Core;
using Orbit.Entities;
using ServerConfig = Orbit.Helpers.ServerConfig;
using Orbit.Navigation;
using Orbit.Quests;
using Orbit.Sain;
using Orbit.Systems;
using Orbit.Tasks.Actions;
using SPTushonka.Common.Http;
using UnityEngine;

namespace OrbitObserver;

[BepInPlugin(Id, "ORBIT raid observer", "0.1.0")]
[BepInDependency("com.chazut.orbit")]
[BepInProcess("EscapeFromTarkov.exe")]
public sealed class Observer : BasePlugin
{
    private const string Id = "local.spt.orbitobserver";
    private sealed record Request(string run, string map, int world, string feed, string mode, string profile, BotTrial.Spec botTrial);
    private static Request request;
    private static string events;
    private static float next;
    private static readonly HashSet<string> sent = new();
    private static readonly Dictionary<int, Vector3> positions = new();
    private static readonly HashSet<int> jumps = new();
    private static readonly HashSet<int> left = new();
    private static readonly Dictionary<int, (string Name, nint Player)> exits = new();
    private static readonly HashSet<int> watching = new();
    private static readonly Dictionary<int, HashSet<string>> inventories = new();
    private static bool closed;

    public override void Load()
    {
        var file = Environment.GetEnvironmentVariable("ORBIT_NAV_RUN_REQUEST");
        if (string.IsNullOrEmpty(file)) return;
        request = JsonSerializer.Deserialize<Request>(File.ReadAllText(file));
        if (request?.profile != "SAINTest" || request.world != 1 || string.IsNullOrWhiteSpace(request.run)
            || !Path.IsPathFullyQualified(request.feed) || Path.GetDirectoryName(request.feed) != Path.GetDirectoryName(file))
            throw new InvalidDataException("Mismatched test request");
        events = Path.ChangeExtension(request.feed, "events.jsonl");
        var harmony = new Harmony(Id);
        void Observe(Type type, string name, string handler)
        {
            harmony.Patch(AccessTools.Method(type, name), postfix: new HarmonyMethod(typeof(Observer), handler));
        }
        Observe(typeof(WaypointGatherer), nameof(WaypointGatherer.CreateSyntheticWaypoint), nameof(Patrol));
        Observe(typeof(WaypointSystem), "InitializeRush", nameof(Authored));
        Observe(typeof(OrbitManager), nameof(OrbitManager.Dispose), nameof(Disposed));
        if (request.mode == "Populated")
        {
            if (request.botTrial != null)
                BotTrial.Install(harmony, request.botTrial, request.map, request.profile, (kind, data) => Guard(() => Event(kind, data)));
            Observe(typeof(OrbitManager), nameof(OrbitManager.Update), nameof(Sample));
            Observe(typeof(MovementSystem), "RescueTeleportToConnectedPoint", nameof(Rescued));
            Observe(typeof(MovementSystem), "RescueTeleportNearSquadmate", nameof(Rescued));
            harmony.Patch(AccessTools.Method(typeof(ExtractAction), "DespawnAgent"),
                prefix: new HarmonyMethod(typeof(Observer), nameof(Departing)),
                postfix: new HarmonyMethod(typeof(Observer), nameof(Departed)));
            OrbitDoorEvents.Changed += (door, op) => Guard(() => Event("door", new { door.Id, operation = op.ToString(), state = door.DoorState.ToString() }));
            OrbitInteractionEvents.Changed += (obj, op) => Guard(() => Event("interaction", new { obj.Id, operation = op.ToString() }));
        }
        Event("ready", new { request.mode });
    }

    private static void Guard(Action write)
    {
        if (closed) return;
        try { write(); }
        catch (Exception e)
        {
            try { Event("error", new { error = e.GetType().Name }); }
            catch (Exception) { closed = true; }
        }
    }

    private static void Event(string kind, object data) =>
        File.AppendAllText(events, JsonSerializer.Serialize(new { request.run, request.map, request.world, kind, frame = Time.frameCount, data }) + "\n");

    private static void Feed(string target, string type, string name, string state, Vector3? pos = null,
        string zone = null, string template = null)
    {
        if (!sent.Add(target)) return;
        File.AppendAllText(request.feed, JsonSerializer.Serialize(new { request.run, request.map, request.world,
            target, type, name, state, x = pos?.x, y = pos?.y, z = pos?.z, zone, template }) + "\n");
    }

    private static void Patrol(Vector3 position) => Guard(() =>
        Feed(FormattableString.Invariant($"patrol:{position.x:F2},{position.y:F2},{position.z:F2}"),
            "patrol", "Generated patrol", "generated", position));

    private static void Authored() => Guard(() =>
    {
        foreach (var p in ServerConfig.Rush.Points(request.map))
        {
            var state = p.Enabled ? "enabled" : "disabled";
            Feed("rush:" + p.Id, "rush", p.Name, state, new Vector3(p.X, p.Y, p.Z));
            if (p.LootX != 0 || p.LootY != 0 || p.LootZ != 0)
                Feed("loot:" + p.Id, "rush_loot", p.Name, state, new Vector3(p.LootX, p.LootY, p.LootZ));
        }
        var rows = JsonSerializer.Deserialize<QuestDestination[]>(RequestHandler.GetJson("/orbit/quest-destinations"));
        foreach (var row in rows.Where(r => !r.IsVanilla && (r.Maps.Length == 0 || r.Maps.Any(m =>
                     m.Equals(request.map, StringComparison.OrdinalIgnoreCase) || m.Equals("any", StringComparison.OrdinalIgnoreCase)))))
            foreach (var key in row.Targets)
            {
                bool item = key.StartsWith("item:", StringComparison.Ordinal);
                Feed($"mod:{row.QuestId}:{row.ConditionId}:{key}", item ? "quest_item" : "quest_trigger", key,
                    row.Maps.Length == 0 ? "unspecified_map" : "expected", zone: item ? null : key, template: item ? key[5..] : null);
            }
        Event("catalog", new { quests = rows.Length, addon_or_repeatable = rows.Count(r => !r.IsVanilla) });
    });

    private static void Sample(OrbitManager __instance) => Guard(() =>
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1;
        var world = Singleton<GameWorld>.Instance;
        if (world?.MainPlayer?.Profile?.Nickname != request.profile || !string.Equals(world.LocationId, request.map, StringComparison.OrdinalIgnoreCase))
            return;
        var owners = new Dictionary<string, int>();
        foreach (var agent in __instance.AgentData.Entities.Values)
        {
            var bot = agent?.Bot;
            if (bot == null || agent.Player == null) continue;
            var id = agent.Id;
            if (bot.LeaveData != null && watching.Add(id))
                bot.LeaveData.OnLeave += (BotOwner owner) => Guard(() =>
                {
                    if (owner?.Pointer == bot.Pointer && exits.TryGetValue(id, out var where))
                    {
                        left.Add(id);
                        Event("leave", new { id, target = where.Name, alive = owner.GetPlayer?.HealthController?.IsAlive });
                    }
                });
            var layer = bot.Brain?.BaseBrain?.CurLayerInfo;
            var position = agent.Player.Position;
            var jump = positions.TryGetValue(id, out var previous) && Vector3.Distance(previous, position) > 15;
            if (jump) jumps.Add(id);
            positions[id] = position;
            var squad = agent.Squad;
            var equipment = agent.Player.Inventory?.Equipment;
            var held = new HashSet<string>();
            if (equipment != null)
                foreach (var item in equipment.GetAllItems())
                {
                    if (item == null || string.IsNullOrEmpty(item.Id) || !held.Add(item.Id)) continue;
                    if (!owners.TryAdd(item.Id, id))
                        Event("shared_item", new { id, other = owners[item.Id] });
                }
            int gained = inventories.TryGetValue(id, out var previousItems) ? held.Count(k => !previousItems.Contains(k)) : 0;
            if (equipment != null) inventories[id] = held;
            Event("bot", new { id, role = bot.Profile?.Info?.Settings?.Role.ToString(), squad = squad?.Id,
                members = squad?.Members.Count, leader = agent.IsLeader, active = agent.IsActive,
                layer = layer?.Name(), priority = layer?.Priority, combat = bot.Memory?.GoalEnemy != null,
                ghost = OrbitTelemetry.IsBotDormant(agent.Player.ProfileId), brain = SainPersonality.GetBrainName(bot),
                archetype = squad?.Archetype.ToString(), pending = squad?.SainResolutionPending,
                objective = agent.Objective?.Status.ToString(), category = agent.Objective?.Location?.Category.ToString(),
                items = held.Count, gained, jump, x = position.x, y = position.y, z = position.z });
        }
        foreach (var id in left.ToArray())
        {
            var exit = exits[id];
            if (__instance.AgentData.Entities.Values.Any(a => a.Id == id) || world.AllAlivePlayersList == null
                || world.AllAlivePlayersList.Any(p => p != null && p.Pointer == exit.Player)) continue;
            Event("removed", new { id, target = exit.Name, roster_absent = true });
            left.Remove(id);
        }
    });

    private static void Rescued(Agent agent, bool __result) => Guard(() =>
    {
        if (!__result) return;
        jumps.Add(agent.Id);
        Event("rescue", new { id = agent.Id });
    });

    private static void Departing(Agent agent, bool recoverNoBackpack, bool preserveApproach) => Guard(() =>
    {
        if (agent.Objective?.Location?.Target is not ExfiltrationPoint exfil) return;
        var id = agent.Id;
        var target = exfil.Settings.Name;
        Collider volume = exfil._collider;
        if (volume == null) volume = exfil.GetComponent<Collider>();
        var feet = agent.Player.Position;
        var entry = agent.Bot.Profile.Info.EntryPoint;
        var entries = exfil.EligibleEntryPoints;
        bool eligible = exfil.Status == EExfiltrationStatus.RegularMode && (exfil.Requirements == null || exfil.Requirements.Length == 0)
            && (entries == null || entries.Length == 0 || (!string.IsNullOrEmpty(entry) && entries.Contains(entry)));
        exits[id] = (target, agent.Player.Pointer);
        Event("depart", new { id, target, eligible, trigger_inside = volume != null && volume.enabled
            && (volume.ClosestPoint(feet) - feet).sqrMagnitude < .0001f, forced = recoverNoBackpack || preserveApproach,
            rescued = jumps.Contains(id), extraction_timeout = preserveApproach });
    });

    private static void Departed(Agent agent, bool __result) => Guard(() =>
    {
        if (__result || agent == null) return;
        left.Remove(agent.Id);
        exits.Remove(agent.Id);
    });

    private static void Disposed() => Guard(() =>
    {
        Event("disposed", new { watched = watching.Count, pending_leaves = left.Count });
        closed = true;
    });
}
