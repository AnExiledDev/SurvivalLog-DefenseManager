using System;
using System.Collections.Generic;
using DefenseManager.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace DefenseManager.Adapters;

/// <summary>
/// The game's side of the power pass: the home's outdoor defenses with their power switches, the zombie wave, the
/// living zombies' positions, and the game clock. A switch goes through PowerManager.SetConsumerSwitch, the call the
/// defense's own power toggle makes. Each call fails soft: an exception is logged once per kind of call and answered
/// as nothing read or nothing switched, and one defense that cannot be read is left out while the rest are not.
/// </summary>
internal sealed class GamePower : IPowerGame
{
    private readonly Action<string> _log;
    private readonly HashSet<string> _reportedFailures = new();

    // The pass runs twice a second; a type's name is a table lookup and a translation, so each is kept per table and
    // language. A type that has no power switch is kept as null and its defenses are not read at all.
    private readonly RowCache<TableKey, string> _names = new();

    private readonly DefenseParts _parts;
    private readonly ZombieParts _zombies;

    // The zombies are read only if the pass asks about them (see PowerControl), from the game objects of the latest
    // read, and at most once per read.
    private readonly Func<IReadOnlyList<Spot>> _readZombies;
    private readonly Func<bool> _hasZombies;
    private static readonly List<ZombiePart> NoZombies = new();
    private List<ZombiePart>? _livingZombies;
    private bool _wereZombiesRead;

    // Filled again by each read. A scene is used only within the pass or press that read it, so the lists can be reused.
    private readonly List<PowerUnit> _units = new();
    private readonly List<Spot> _zombieSpots = new();
    private AgentManager? _agents;
    private TowerWaveManager? _waves;
    private GameLoad _load;

    // The tower table the upgrade chain was read from, held so its address cannot be reused by another table.
    private Il2CppSystem.Collections.Generic.Dictionary<int, Config_TowerDevice>? _towerTable;
    private UpgradeChain _upgrades = UpgradeChain.None;

    public GamePower(Action<string> log, DefenseParts parts)
    {
        _log = log;
        _parts = parts;
        _zombies = new ZombieParts(log);
        _readZombies = ReadZombies;
        _hasZombies = HasZombies;
    }

    public PowerScene? ReadPower()
    {
        try
        {
            return ReadScene();
        }
        catch (Exception ex)
        {
            ReportOnce("power read", ex);

            return null;
        }
    }

    /// <summary>
    /// Which defense type upgrades to which, from the game's tower table (Config_TowerDevice.UpgradeToId), read once per
    /// table. None while no table is loaded or when it cannot be read: each defense then goes by its own type alone.
    /// </summary>
    public UpgradeChain Upgrades()
    {
        try
        {
            var table = GameSingleton.Existing<ConfigManager>()?._Config_TowerDevice_Dict;

            if (table == null || table.Count == 0) return UpgradeChain.None;

            if (_towerTable != null && _towerTable.Pointer == table.Pointer) return _upgrades;

            var upgrades = new List<(int From, int To)>();

            foreach (var row in table.Values)
            {
                if (row != null) upgrades.Add((row.ID, row.UpgradeToId));
            }

            _upgrades = UpgradeChain.From(upgrades);
            _towerTable = table;

            return _upgrades;
        }
        catch (Exception ex)
        {
            ReportOnce("upgrade table read", ex);

            return UpgradeChain.None;
        }
    }

    /// <summary>
    /// The game ignores the call while its power switches are locked, so the switch is read back rather than assumed.
    /// </summary>
    public bool? TrySwitch(long defenseId, bool isOn)
    {
        try
        {
            var power = GameSingleton.Existing<BattleLogicWorld>()?._PowerManager;

            if (power == null) return null;

            power.SetConsumerSwitch(defenseId, isOn);

            return power.IsConsumerOn(defenseId);
        }
        catch (Exception ex)
        {
            ReportOnce("power switch", ex);

            return null;
        }
    }

    /// <summary>Null with no game loaded, in the prologue, or before the game's power system exists.</summary>
    private PowerScene? ReadScene()
    {
        var game = GameDefenses.LoadedGame();

        if (game == null) return null;

        var (world, config, agents, _) = game.Value;
        var power = world._PowerManager;
        var clock = world._GameTimeManager;
        var waves = world._TowerWaveManager;

        if (power == null || clock == null) return null;

        var load = ReadLoad(world);
        _agents = agents;
        _waves = waves;
        _load = load;
        LetGoOfZombies();

        return new PowerScene(ReadUnits(agents, config, load, power), waves?.IsWaveActive() ?? false, new LazyList<Spot>(_readZombies), clock.GetTotalSeconds(), power.IsLocked, load) { HasZombies = _hasZombies };
    }

    /// <summary>
    /// The zombies kept by the last read are dropped once a whole pass goes by without reading them, so a base that
    /// stops asking about zombies does not hold on to their game objects.
    /// </summary>
    private void LetGoOfZombies()
    {
        if (!_wereZombiesRead) _zombies.Forget();

        _wereZombiesRead = false;
        _livingZombies = null;
    }

    /// <summary>
    /// The load, by the addresses of the game objects behind it. The world and the save data are both taken because it
    /// is not known whether the game builds a new world for every load, while a load reads its save into new save data.
    /// </summary>
    internal static GameLoad ReadLoad(BattleLogicWorld world)
    {
        var save = GameSingleton.Existing<GameSaveManager>()?.gameSave;

        return new GameLoad(world.Pointer.ToInt64(), save?.Pointer.ToInt64() ?? 0);
    }

    private List<PowerUnit> ReadUnits(AgentManager agents, ConfigManager config, GameLoad load, PowerManager power)
    {
        var parts = _parts.Read(agents, config, load);
        var units = _units;

        units.Clear();
        _names.Follow(new TableKey(config.Pointer.ToInt64(), GameLanguage.IsChinese(), IconIndex.Empty));

        for (var i = 0; i < parts.Count; i++)
        {
            try
            {
                if (ReadUnit(parts[i], config, power) is { } unit) units.Add(unit);
            }
            catch (Exception ex)
            {
                ReportOnce("power defense read", ex);
            }
        }

        return units;
    }

    /// <summary>
    /// A defense with no durability to read counts as broken, so it is never switched. Only electrical defenses are
    /// read: the pass switches nothing else, and a power button on any other defense answers that it has no switch,
    /// which is what a defense left out of the read answers too.
    /// </summary>
    private PowerUnit? ReadUnit(DefensePart part, ConfigManager config, PowerManager power)
    {
        if (NameOfSwitched(config, part.ConfigId) is not { } name) return null;

        var hasState = part.TryReadState(out var state);
        var isBroken = !hasState || state.IsBroken;
        var isOperational = hasState && state.IsOperational;

        return new PowerUnit(part.Id, part.ConfigId, name, part.Position(), IsElectrical: true, isBroken, isOperational, power.IsConsumerOn(part.Id));
    }

    /// <summary>The name of an electrical defense type, or null for a type that is not one.</summary>
    private string? NameOfSwitched(ConfigManager config, int configId)
    {
        if (_names.TryGet(configId, out var known)) return known;

        var row = GameDefenses.FurnitureRow(config, configId);
        var isSwitched = row != null && row.SlotType == GameDefenses.DefenseSlot && row.IsElectrical;

        return _names.Add(configId, isSwitched ? GameDefenses.NameOf(config, row!, configId) : null);
    }

    /// <summary>
    /// Where the living zombies at the base are (see <see cref="ZombieParts"/>). A read that throws stops the pass, as a
    /// failed read of the rest of the scene does: switching on a guess about the zombies could turn a defense off with
    /// zombies at the door.
    /// </summary>
    private IReadOnlyList<Spot> ReadZombies()
    {
        var spots = _zombieSpots;
        var living = LivingZombies();

        spots.Clear();

        try
        {
            for (var i = 0; i < living.Count; i++) spots.Add(living[i].Position());

            return spots;
        }
        catch (Exception ex)
        {
            ReportOnce("zombie read", ex);

            throw;
        }
    }

    /// <summary>Whether <see cref="ReadZombies"/> would find any zombie, without reading where they are.</summary>
    private bool HasZombies() => LivingZombies().Count > 0;

    private List<ZombiePart> LivingZombies()
    {
        if (_livingZombies != null) return _livingZombies;

        if (_agents == null || _waves == null) return _livingZombies = NoZombies;

        try
        {
            _wereZombiesRead = true;

            return _livingZombies = _zombies.Read(_agents, _waves, _load);
        }
        catch (Exception ex)
        {
            ReportOnce("zombie read", ex);

            throw;
        }
    }

    private void ReportOnce(string operation, Exception ex)
    {
        if (_reportedFailures.Add(operation)) _log($"{operation} failed (each kind reported once): {ex}");
    }
}
