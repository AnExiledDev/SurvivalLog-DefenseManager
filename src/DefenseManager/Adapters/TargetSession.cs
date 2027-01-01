using System;
using System.Collections.Generic;
using System.Diagnostics;
using DefenseManager.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace DefenseManager.Adapters;

/// <summary>
/// Who each defense attacks first: the loaded save's target settings, the panel's target buttons, and the pick itself
/// when the game is about to aim or strike (see <see cref="TargetPatch"/>).
/// </summary>
internal sealed class TargetSession
{
    /// <summary>The game loops over its defenses four times a second, so the settings are not looked up for each of them.</summary>
    private static readonly long PolicyTicks = Stopwatch.Frequency / 2;

    private readonly TargetSlot _slot;
    private readonly Func<UpgradeChain> _upgrades;
    private readonly ZombieParts _parts;
    private readonly Action<string> _log;
    private readonly TargetPicker _picker = new();
    private readonly Dictionary<long, long> _aimedAt = new();
    private readonly Dictionary<(int Zombie, int Defense), bool> _cannotBeHit = new();
    private readonly List<(ZombiePart Part, TargetZombie Zombie)> _seen = new();
    private readonly List<TargetZombie> _zombies = new();
    private TargetPriority _global = TargetPriority.GameDefault;
    private TargetPolicy? _policy;
    private TargetPolicy? _current;
    private long _nextPolicyAt;
    private int _seenFrame = -1;
    private GameLoad _load;
    private string? _reportedUnreadableSave;

    public TargetSession(TargetSlot slot, Func<UpgradeChain> upgrades, Action<string> log)
    {
        _slot = slot;
        _upgrades = upgrades;
        _parts = new ZombieParts(log);
        _log = log;
    }

    /// <summary>Called on the main thread at start and after each change; the next aim or strike goes by it.</summary>
    public void Use(TargetPriority global)
    {
        _global = global;
        _nextPolicyAt = 0;
    }

    /// <summary>The loaded save's settings with the global default, or null with no save loaded or a file that cannot be read.</summary>
    public TargetPolicy? Policy()
    {
        _slot.Follow(SaveSlot.CurrentKey());

        var load = _slot.Load();

        LogLoad(load);

        if (load is not (SettingsLoad.Read or SettingsLoad.AlreadyRead)) return null;

        var upgrades = _upgrades();

        if (_policy is not { } kept || !ReferenceEquals(kept.Settings, _slot.Settings) || kept.Global != _global || !ReferenceEquals(kept.Upgrades, upgrades))
        {
            _policy = new TargetPolicy(_slot.Settings, _global) { Upgrades = upgrades };
        }

        return _policy;
    }

    public string Press(SettingScope scope, long defenseId, TargetPriority? priority, Survey? survey)
    {
        Policy();

        var message = TargetPress.Set(scope, defenseId, priority, survey, _slot, _global, _upgrades(), GameLanguage.IsChinese());
        _nextPolicyAt = 0;

        return message;
    }

    /// <summary>
    /// The zombie a gun is to aim at, or <see cref="TargetPicker.Nobody"/> to leave the pick to the game: the player
    /// left it on Default, or nobody is in range.
    /// </summary>
    public long Aim(Furniture gun, TowerDeviceComponent device)
    {
        if (PriorityOf(gun) is not { } choice) return TargetPicker.Nobody;

        var picked = _picker.Aim(Zombies(configId: null), choice.Position, device._AttackRangeSqr_k__BackingField, choice.Priority, _aimedAt.GetValueOrDefault(gun._InstanceId_k__BackingField));

        _aimedAt[gun._InstanceId_k__BackingField] = picked;

        return picked;
    }

    /// <summary>Fills the list with the zombies a strike is to hit. False leaves the strike to the game.</summary>
    public bool TryPickHits(Furniture defense, TowerDeviceComponent device, Func<long, long> markedFor, List<long> hits)
    {
        var limit = device._MaxHitTargets_k__BackingField;

        if (limit <= 0 || PriorityOf(defense) is not { } choice) return false;

        var isAimed = GameTowers.IsAimed(defense._AgentConfigId_k__BackingField);

        // A gun that hits one zombie hits the one it is aimed at, which was picked already.
        if (isAimed && limit == 1) return false;

        var id = defense._InstanceId_k__BackingField;
        var aimed = TargetPicker.Nobody;

        if (isAimed)
        {
            aimed = markedFor(id);

            if (aimed <= 0) aimed = _aimedAt.GetValueOrDefault(id);
        }

        // The game rolls a zombie's dodge only against a defense that does not aim.
        return _picker.TryPickHits(Zombies(isAimed ? null : defense._AgentConfigId_k__BackingField), choice.Position, device._AttackRangeSqr_k__BackingField, choice.Priority, limit, aimed, hits);
    }

    private (TargetPriority Priority, Spot Position)? PriorityOf(Furniture defense)
    {
        if (CurrentPolicy() is not { } policy || policy.IsAll(TargetPriority.GameDefault)) return null;

        if (AgentTools.GetAgentComponent<TransformComponent>(defense) is not { } transform) return null;

        var at = transform.Position;
        var position = new Spot(at.x, at.y, at.z);
        var priority = policy.ModeOf(DefenseKey.Of(defense._AgentConfigId_k__BackingField, position));

        return priority == TargetPriority.GameDefault ? null : (priority, position);
    }

    private TargetPolicy? CurrentPolicy()
    {
        var now = Stopwatch.GetTimestamp();

        if (now < _nextPolicyAt) return _current;

        _nextPolicyAt = now + PolicyTicks;
        _current = Policy();

        // The player can change the crawlers' dodge chances at any time.
        _cannotBeHit.Clear();

        if (_current == null || _current.IsAll(TargetPriority.GameDefault)) LetGo();

        return _current;
    }

    /// <summary>The living zombies, with the health each has right now: an earlier defense may have hit it this same frame.</summary>
    private List<TargetZombie> Zombies(int? configId)
    {
        See();
        _zombies.Clear();

        foreach (var (part, zombie) in _seen)
        {
            if (!part.IsDead) _zombies.Add(zombie with { Health = part.Health, CannotBeHit = configId is { } defense && CannotBeHit(part.TypeId, defense) });
        }

        return _zombies;
    }

    /// <summary>Reads where everyone is once a frame, however many defenses ask.</summary>
    private void See()
    {
        var frame = UnityFrame.Count();

        if (frame == _seenFrame) return;

        _seen.Clear();
        _seenFrame = frame;

        var world = GameSingleton.Existing<BattleLogicWorld>();

        if (world?._AgentManager is not { } agents || world._TowerWaveManager is not { } waves) return;

        var load = GamePower.ReadLoad(world);

        if (load != _load) _aimedAt.Clear();

        _load = load;

        foreach (var part in _parts.Read(agents, waves, load, isWithWanderers: true))
        {
            if (part.IsZombie) _seen.Add((part, new TargetZombie(part.Id, part.Position(), part.Health, part.MaxHealth, part.Speed, CrawlerDodge.IsCrawler(part.TypeId))));
        }
    }

    private bool CannotBeHit(int zombieType, int configId)
    {
        if (!_cannotBeHit.TryGetValue((zombieType, configId), out var cannot))
        {
            _cannotBeHit[(zombieType, configId)] = cannot = TowerCombatManager.GetDodgeChance(zombieType, configId) >= 1f;
        }

        return cannot;
    }

    /// <summary>With no defense to pick for, the zombies' game objects are not held on to.</summary>
    private void LetGo()
    {
        _seen.Clear();
        _seenFrame = -1;
        _aimedAt.Clear();
        _parts.Forget();
    }

    private void LogLoad(SettingsLoad load)
    {
        switch (load)
        {
            case SettingsLoad.Read:
                _reportedUnreadableSave = null;
                _log($"target settings for save {_slot.Save}: {_slot.Settings.Defenses.Count} defense and {_slot.Settings.Types.Count} type settings");
                break;
            case SettingsLoad.Unreadable when _slot.Save != _reportedUnreadableSave:
                _reportedUnreadableSave = _slot.Save;
                _log($"target settings for save {_slot.Save} could not be read; the game picks every target until they can be");
                break;
        }
    }
}
