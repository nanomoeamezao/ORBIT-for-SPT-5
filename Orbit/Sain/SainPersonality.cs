using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using EFT;
using Orbit.Helpers;
using UnityEngine;

namespace Orbit.Sain;

/// <summary>
/// Reflective lookup against the SAIN plugin to read a bot's currently- assigned personality brain name (e.g.
/// "Rat", "GigaChad", "Wreckless"). SAIN is a hard dependency, but the brain attachment is asynchronous — the
/// BotComponent lives in <c>SAIN.Components.BotManagerComponent.Bots</c> (a dictionary keyed by Profile.Id,
/// not a UnityEngine Component on the BotOwner GameObject), and SAIN populates it 1-2 seconds after spawn.
/// Brain name resolution therefore returns null during that window — callers must defer use of the result
/// (see the deferred-personality path in <see cref="Orbit.Core.SquadRegistry"/>).
/// </summary>
public static class SainPersonality
{
    private static bool _initAttempted;
    private static bool _typesResolved;
    private static Type _botManagerComponentType;
    private static Type _ePersonalityType;
    private static PropertyInfo _botsProperty;
    private static PropertyInfo _instanceProperty;
    private static PropertyInfo _managerWorldProperty;
    private static object _cachedBotManager;
    private static GameWorld _cachedBotManagerWorld;

    private static readonly CachedProperty _valuesAccessor = new("Values");
    private static readonly CachedProperty _playerAccessor = new("Player");
    private static readonly CachedProperty _profileIdAccessor = new("ProfileId");
    private static readonly CachedProperty _infoAccessor = new("Info");
    private static readonly CachedProperty _personalityAccessor = new("Personality");
    private static readonly CachedProperty _moverAccessor = new("Mover");
    private static readonly CachedProperty _movingAccessor = new("Moving");
    private static readonly CachedProperty _pathAccessor = new("ActivePath");
    private static readonly CachedProperty _destinationAccessor = new("Destination");

    // Cache metadata only, never bot instances or personality values. Accessors remain valid across
    // raids, and separate entries support mixed component/player types without repeating discovery.
    private sealed class CachedProperty(string name)
    {
        private readonly Dictionary<Type, PropertyInfo> _properties = new();

        public object Read(object instance)
        {
            if (instance == null) return null;
            var type = instance.GetType();
            if (!_properties.TryGetValue(type, out var property))
            {
                property = type.GetProperty(name);
                _properties.Add(type, property);
            }
            return property?.GetValue(instance);
        }
    }

    private static object FindBotComponent(BotOwner bot)
    {
        if (bot == null) return null;
        InitIfNeeded();
        if (!_typesResolved) return null;
        var profileId = bot.Profile?.Id;
        if (string.IsNullOrEmpty(profileId)) return null;
        var manager = ResolveBotManager();
        var bots = manager == null ? null : _botsProperty.GetValue(manager);
        if (bots is IDictionary dictionary && dictionary.Contains(profileId) && dictionary[profileId] is { } direct
            && MatchesProfile(direct, profileId)) return direct;
        if (_valuesAccessor.Read(bots) is not IEnumerable values) return null;
        foreach (var component in values)
            if (MatchesProfile(component, profileId)) return component;
        return null;
    }

    private static bool MatchesProfile(object component, string profileId)
        => _profileIdAccessor.Read(_playerAccessor.Read(component)) as string == profileId;

    internal static bool TryGetMovementTarget(BotOwner bot, out Vector3 target)
    {
        target = default;
        try
        {
            var mover = _moverAccessor.Read(FindBotComponent(bot));
            if (_movingAccessor.Read(mover) is not true
                || _destinationAccessor.Read(_pathAccessor.Read(mover)) is not Vector3 destination) return false;
            target = destination;
            return true;
        }
        catch (Exception ex)
        {
            Log.Debug($"SAIN movement lookup failed: {ex.Message}");
            return false;
        }
    }

    public static bool IsSainAvailable => _typesResolved;

    internal static void ClearRaid()
    {
        _cachedBotManager = null;
        _cachedBotManagerWorld = null;
    }

    public static void InitIfNeeded()
    {
        if (_initAttempted) return;
        _initAttempted = true;

        try
        {
            _botManagerComponentType = Type.GetType("SAIN.Components.BotManagerComponent, SAIN");
            // SAIN 4.5 moved the enum to the SAIN.Preset.Shared assembly; older versions keep it in SAIN.
            _ePersonalityType = Type.GetType("SAIN.Preset.Shared.Models.Preset.Personalities.EPersonality, SAIN.Preset.Shared")
                                ?? Type.GetType("SAIN.Models.Preset.Personalities.EPersonality, SAIN");
            if (_botManagerComponentType == null)
            {
                Log.Info("SainPersonality: SAIN.Components.BotManagerComponent not found — SAIN missing or version-mismatched. Every PMC will resolve to Average.");
                return;
            }
            if (_ePersonalityType == null)
            {
                Log.Info("SainPersonality: SAIN.Models.Preset.Personalities.EPersonality not found — SAIN missing or version-mismatched. Every PMC will resolve to Average.");
                return;
            }
            _botsProperty = _botManagerComponentType.GetProperty("Bots", BindingFlags.Public | BindingFlags.Instance);
            _instanceProperty = _botManagerComponentType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            _managerWorldProperty = _botManagerComponentType.GetProperty("GameWorld", BindingFlags.Public | BindingFlags.Instance);
            _typesResolved = _botsProperty != null;
            Log.Info($"SainPersonality: reflection ready={_typesResolved} (BotManagerComponent={_botManagerComponentType.FullName}, EPersonality={_ePersonalityType.FullName}, BotsProp={_botsProperty != null}, InstanceProp={_instanceProperty != null})");
        }
        catch (Exception ex)
        {
            Log.Warning($"SainPersonality.InitIfNeeded threw: {ex.Message} — every PMC will resolve to Average");
            _typesResolved = false;
        }
    }

    private static object ResolveBotManager()
    {
        GameWorld gameWorld = null;
        try { gameWorld = Singleton<GameWorld>.Instance; }
        catch (Exception ex) { Log.Debug($"SainPersonality.ResolveBotManager: GameWorld.Instance threw: {ex.Message}"); }

        // SainPersonality is a STATIC class, so _cachedBotManager outlives the raid. It holds a plain
        // `object`, so a `!= null` check never trips Unity's destroyed-object "fake null" — at the 2nd
        // raid of a session we'd hand back the PREVIOUS raid's BotManagerComponent, whose Bots dict is
        // keyed by last raid's profileIds → every current bot reads as (none) → Average → timeout. Tie
        // the cache to the GameWorld it came from and drop it the moment the raid changes. (raid-review
        // re-resolves from a fresh GameWorld every call, which is why it never hit this.)
        if (!Orbit.Helpers.Same.Ref(gameWorld, _cachedBotManagerWorld))
        {
            _cachedBotManager = null;
            _cachedBotManagerWorld = gameWorld;
        }

        if (_cachedBotManager != null) return _cachedBotManager;
        if (gameWorld == null) return null;

        if (_instanceProperty != null)
        {
            try
            {
                var instance = _instanceProperty.GetValue(null);
                if (instance != null && (_managerWorldProperty == null
                    || Orbit.Helpers.Same.Ref(gameWorld, _managerWorldProperty.GetValue(instance))))
                    return _cachedBotManager = instance;
            }
            catch (Exception ex)
            {
                Log.Debug($"SainPersonality.ResolveBotManager via Instance property failed: {ex.Message}");
            }
        }
        try
        {
            var component = gameWorld.GetComponent(_botManagerComponentType);
            if (_botManagerComponentType.IsInstanceOfType(component)) return _cachedBotManager = component;
        }
        catch (Exception ex)
        {
            Log.Debug($"SainPersonality.ResolveBotManager via GameWorld.GetComponent failed: {ex.Message}");
        }
        return null;
    }

    /// <summary>
    /// Reads the SAIN-assigned brain name for the given bot. Returns null if SAIN isn't loaded, the
    /// BotComponent hasn't been attached yet (typical in the 1-2 seconds after spawn), or the per-bot Info /
    /// Personality field couldn't be read. Caller must be defensive against the null and retry later if
    /// appropriate.
    /// </summary>
    public static string GetBrainName(BotOwner bot)
    {
        try
        {
            var info = _infoAccessor.Read(FindBotComponent(bot));
            if (info == null) return null;
            var personality = _personalityAccessor.Read(info);
            if (personality == null) return null;
            if (Enum.IsDefined(_ePersonalityType, personality))
                return Enum.GetName(_ePersonalityType, personality);
            return personality.ToString();
        }
        catch (Exception ex)
        {
            Log.Debug($"SainPersonality.GetBrainName({bot}) failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Maps a SAIN brain name to one of the five archetypes using the user's F12 mapping strings
    /// (comma-separated lists per archetype). Null / unknown brain names map to <see
    /// cref="PersonalityArchetype.Average"/>.
    /// </summary>
    public static PersonalityArchetype MapBrainToArchetype(string brainName)
    {
        if (string.IsNullOrWhiteSpace(brainName)) return PersonalityArchetype.Average;
        if (ContainsToken(ServerConfig.Personalities.BrainsTimmy, brainName)) return PersonalityArchetype.Timmy;
        if (ContainsToken(ServerConfig.Personalities.BrainsCautious, brainName)) return PersonalityArchetype.Cautious;
        if (ContainsToken(ServerConfig.Personalities.BrainsAggressive, brainName)) return PersonalityArchetype.Aggressive;
        if (ContainsToken(ServerConfig.Personalities.BrainsVeryAggressive, brainName)) return PersonalityArchetype.VeryAggressive;
        // Explicit Average mapping (default "Normal") — keeps the fallback semantic but lets the user surface
        // specific brain names in the F12 list. Unknown brains still fall through to Average via the return
        // below.
        if (ContainsToken(ServerConfig.Personalities.BrainsAverage, brainName)) return PersonalityArchetype.Average;
        return PersonalityArchetype.Average;
    }

    private static bool ContainsToken(string commaSeparated, string token)
    {
        if (string.IsNullOrEmpty(commaSeparated) || string.IsNullOrEmpty(token)) return false;
        foreach (var part in commaSeparated.Split(','))
        {
            if (string.Equals(part.Trim(), token, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
}
