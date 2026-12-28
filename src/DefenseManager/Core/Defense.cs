using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// One outdoor defense (a trap or barricade, never a door or window) as the game holds it. Icon is the page-relative
/// path of its picture, or null. Cost is what a full repair takes right now, item id to count, and is empty when the
/// repair is free or none is needed. RepairBlockedReason is the game's reason for refusing the repair (the check
/// behind the Repair button in its menu), null when the game would allow it. The two queued flags say whether the
/// character already has a repair or a removal of this defense lined up. Power is null for a defense that runs on no
/// electricity. Squares names the yard squares the defense covers, the one it was placed on first. Since 1.2 some
/// defenses cover more than one square. It is null when the game names none, and then the defense is on the square
/// nearest it. Supply is null for a defense that needs no ammo or fuel. IsUpgradeQueued says the character already has its
/// upgrade lined up.
/// </summary>
public sealed record Defense(
    long Id,
    int ConfigId,
    string Name,
    string? Icon,
    int Current,
    int Max,
    bool IsBroken,
    Spot Position,
    IReadOnlyDictionary<int, int> Cost,
    string? RepairBlockedReason,
    bool IsRepairQueued,
    bool IsRemovalQueued,
    DefensePower? Power = null,
    IReadOnlyList<string>? Squares = null,
    Supply? Supply = null,
    bool IsUpgradeQueued = false)
{
    public bool IsDamaged => Max > 0 && Current < Max;

    /// <summary>Whether the mod switches this defense's power: it runs on electricity and is whole and working.</summary>
    public bool IsPowerManaged => PowerPlanner.IsManaged(Power != null, IsBroken, Power?.IsOperational ?? false);
}

/// <summary>An electrical defense's power switch as the game has it now, and whether the game counts the defense as working.</summary>
public sealed record DefensePower(bool IsOn, bool IsOperational)
{
    private static readonly DefensePower[] Shared = { new(false, false), new(false, true), new(true, false), new(true, true) };

    /// <summary>One of four shared values, so a read makes no new one per defense.</summary>
    public static DefensePower Of(bool isOn, bool isOperational) => Shared[(isOn ? 2 : 0) + (isOperational ? 1 : 0)];
}
