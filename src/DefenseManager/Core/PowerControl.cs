using System;
using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// One outdoor defense as the power pass sees it. Only an electrical defense that is whole and working is switched;
/// the rest are left as the game has them.
/// </summary>
public sealed record PowerUnit(long Id, int ConfigId, string Name, Spot Position, bool IsElectrical, bool IsBroken, bool IsOperational, bool IsOn)
{
    public bool IsManaged => PowerPlanner.IsManaged(IsElectrical, IsBroken, IsOperational);

    public DefenseKey Key => DefenseKey.Of(ConfigId, Position);
}

/// <summary>
/// Which load of a game is running, told apart by the game objects a load builds: its world and its save data. Loading
/// a save again, even the same file, gives a new load whose defenses can reuse the last load's instance ids.
/// </summary>
public readonly record struct GameLoad(long World, long Save);

/// <summary>
/// The home's defenses and what decides their power: whether a zombie wave is running, where the living zombies are,
/// the game clock in game seconds, whether the game's power switches are locked (a switch then does nothing), and
/// which load of the game this is.
/// </summary>
public sealed record PowerScene(IReadOnlyList<PowerUnit> Defenses, bool IsWaveRunning, IReadOnlyList<Spot> Zombies, int Clock, bool IsLocked, GameLoad Load)
{
    /// <summary>
    /// Whether any living zombie is at the base, asked without reading where each one is: it stops at the first. Null
    /// counts <see cref="Zombies"/> instead. Like the zombies, it is asked only when a mode needs it, and a read that
    /// fails throws and stops the pass.
    /// </summary>
    public Func<bool>? HasZombies { get; init; }
}

/// <summary>
/// The game's power switches. None of these throws: a call that fails answers null. The one exception is a scene's
/// zombies, read when the pass first looks at them: a read that fails throws there and stops the pass.
/// </summary>
public interface IPowerGame
{
    /// <summary>The defenses and their surroundings, or null when no game is loaded.</summary>
    PowerScene? ReadPower();

    /// <summary>Flips the defense's switch the way its own menu does; the state read back afterwards, or null when that failed.</summary>
    bool? TrySwitch(long defenseId, bool isOn);
}

/// <summary>Whether a mode wants the defense on, off, or left to the game (null), and why, for the log.</summary>
public readonly record struct PowerNeed(bool? IsOn, string Reason);

public static class PowerPlanner
{
    /// <summary>How long a Proximity defense stays on after the last zombie was in range: ten minutes on the game clock.</summary>
    public const int HoldSeconds = 600;

    /// <summary>The defenses the mod switches. Any other is left exactly as the game has it.</summary>
    public static bool IsManaged(bool isElectrical, bool isBroken, bool isOperational) => isElectrical && !isBroken && isOperational;

    /// <summary>
    /// Wave only answers any living zombie at the base, not just a wave's: a stray zombie that wanders in between waves
    /// is as much a threat.
    /// </summary>
    public static PowerNeed Need(PowerMode mode, bool isWaveRunning, bool areZombiesAtBase, bool isZombieNear, bool isHeld) => mode switch
    {
        PowerMode.AlwaysOn => new PowerNeed(true, "always on"),
        PowerMode.WaveOnly when isWaveRunning => new PowerNeed(true, "a wave is running"),
        PowerMode.WaveOnly when areZombiesAtBase => new PowerNeed(true, "zombies are at the base"),
        PowerMode.WaveOnly => new PowerNeed(false, "no wave is running and no zombies are at the base"),
        PowerMode.Proximity when isZombieNear => new PowerNeed(true, "a zombie is in range"),
        PowerMode.Proximity when isHeld => new PowerNeed(true, "a zombie was in range less than 10 game minutes ago"),
        PowerMode.Proximity => new PowerNeed(false, "no zombie in range for 10 game minutes"),
        PowerMode.GameDefault => new PowerNeed(null, "left to the game"),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "unknown power mode"),
    };

    /// <summary>Range is measured along the ground: a zombie on a slope or a rooftop above a defense is still next to it.</summary>
    public static bool IsNear(Spot defense, IReadOnlyList<Spot> zombies, double range)
    {
        for (var i = 0; i < zombies.Count; i++)
        {
            var zombie = zombies[i];

            if (Square(zombie.X - defense.X) + Square(zombie.Z - defense.Z) <= range * range) return true;
        }

        return false;
    }

    /// <summary>A clock that went back (an earlier save loaded under the same name) ends the hold rather than stretching it.</summary>
    public static bool IsHeld(int? lastNearAt, int clock) => lastNearAt is { } at && clock >= at && clock - at < HoldSeconds;

    private static double Square(double value) => value * value;
}

/// <summary>A switch the pass made, or tried to: the defense, the state it asked for, why, and whether the game took it.</summary>
public sealed record PowerSwitch(PowerUnit Defense, bool IsOn, string Reason, bool IsDone);

/// <summary>
/// The power pass: every managed defense is put in the state its mode wants, and only those not already in it are
/// switched, since turning a defense on costs the grid a tick of power. It remembers, per defense, when a zombie was
/// last in range, for the Proximity hold. That memory is keyed by instance id, which only means one defense within one
/// load, so it is dropped whenever the game is loaded again.
/// </summary>
public sealed class PowerControl
{
    private readonly Dictionary<long, int> _lastNearAt = new();
    private readonly HashSet<long> _failing = new();
    private GameLoad? _load;
    private bool? _hasZombies;
    private PowerPolicy? _checkedPolicy;
    private bool _leavesAllToGame;

    /// <summary>A new save has its own clock and its own defenses, so nothing carries over.</summary>
    public void Forget()
    {
        _lastNearAt.Clear();
        _failing.Clear();
    }

    /// <summary>
    /// True when the last pass stopped at its switch limit with defenses still to settle; the next pass picks them up,
    /// as it reads the scene again and skips the defenses already in the state they want.
    /// </summary>
    public bool IsUnfinished { get; private set; }

    /// <summary>
    /// One pass. Returns the switches worth logging: each one made, and a switch the game refused, the first time only,
    /// so a defense that will not switch does not fill the log twice a second. A switch the game takes costs it a
    /// recount of the grid and a redraw of its power panel, so a caller can cap how many one pass makes
    /// (<paramref name="maxSwitches"/>) and spread the rest over the next frames; a refused switch does not count, so
    /// one defense the game will not switch never holds the others back. With every setting at Default the pass
    /// would switch nothing, so it does not read the game at all.
    /// </summary>
    public IReadOnlyList<PowerSwitch> Run(IPowerGame game, PowerPolicy policy, double range, int maxSwitches = int.MaxValue)
    {
        IsUnfinished = false;
        _hasZombies = null;

        if (LeavesAllToGame(policy))
        {
            // Nothing is read here, so the pass can't see the game being loaded again. The next full pass starts fresh
            // instead: no holds, and a defense that still won't switch is reported again.
            Forget();
            _load = null;

            return Array.Empty<PowerSwitch>();
        }

        var scene = game.ReadPower();

        if (scene == null) return Array.Empty<PowerSwitch>();

        Follow(scene.Load);

        if (scene.IsLocked) return Array.Empty<PowerSwitch>();

        List<PowerSwitch>? switches = null;
        var defenses = scene.Defenses;
        var done = 0;

        for (var i = 0; i < defenses.Count; i++)
        {
            var unit = defenses[i];

            if (!unit.IsManaged || Settle(game, scene, unit, policy.ModeOf(unit.Key), range) is not { } made) continue;

            (switches ??= new List<PowerSwitch>()).Add(made);

            if (made.IsDone && ++done >= maxSwitches && i < defenses.Count - 1)
            {
                IsUnfinished = true;

                break;
            }
        }

        return switches ?? (IReadOnlyList<PowerSwitch>)Array.Empty<PowerSwitch>();
    }

    /// <summary>Worked out again only for a new policy, which the session builds only when a setting changes.</summary>
    private bool LeavesAllToGame(PowerPolicy policy)
    {
        if (ReferenceEquals(policy, _checkedPolicy)) return _leavesAllToGame;

        _checkedPolicy = policy;

        return _leavesAllToGame = policy.IsAll(PowerMode.GameDefault);
    }

    private void Follow(GameLoad load)
    {
        if (_load != load) Forget();

        _load = load;
    }

    /// <summary>
    /// The zombies are looked at only by a mode that asks about them: where they are only in Proximity, and whether any
    /// are at the base only in Wave only between waves. Reading each zombie's position costs a game call, so a base set
    /// to Always on, Default, or Wave only never reads them. A zombie in range is remembered for the hold
    /// only while the defense is in Proximity.
    /// </summary>
    private PowerSwitch? Settle(IPowerGame game, PowerScene scene, PowerUnit unit, PowerMode mode, double range)
    {
        var isProximity = mode == PowerMode.Proximity;
        var isNear = isProximity && PowerPlanner.IsNear(unit.Position, scene.Zombies, range);

        if (isNear) _lastNearAt[unit.Id] = scene.Clock;

        var lastNearAt = isProximity && _lastNearAt.TryGetValue(unit.Id, out var at) ? at : (int?)null;
        var areZombiesAtBase = mode == PowerMode.WaveOnly && !scene.IsWaveRunning && HasZombies(scene);
        var need = PowerPlanner.Need(mode, scene.IsWaveRunning, areZombiesAtBase, isNear, PowerPlanner.IsHeld(lastNearAt, scene.Clock));

        if (need.IsOn is not { } isWanted || isWanted == unit.IsOn)
        {
            _failing.Remove(unit.Id);

            return null;
        }

        var isDone = game.TrySwitch(unit.Id, isWanted) == isWanted;
        var isFirstFailure = !isDone && _failing.Add(unit.Id);

        if (isDone) _failing.Remove(unit.Id);
        if (!isDone && !isFirstFailure) return null;

        return new PowerSwitch(unit, isWanted, $"{PowerModes.Label(mode)}, {need.Reason}", isDone);
    }

    /// <summary>
    /// Wave only between waves needs only whether there are any zombies, so it never reads where they are. Asked of the
    /// game once per pass however many defenses ask.
    /// </summary>
    private bool HasZombies(PowerScene scene) => _hasZombies ??= scene.HasZombies is { } any ? any() : scene.Zombies.Count > 0;
}
