using System;

namespace DefenseManager.Core;

/// <summary>Whether a defense can be lined up for a reload now, and if not, the one reason why.</summary>
public abstract record ReloadVerdict
{
    private ReloadVerdict()
    {
    }

    public sealed record Allowed : ReloadVerdict;

    /// <summary>It takes no ammo or fuel.</summary>
    public sealed record NoSupply : ReloadVerdict;

    public sealed record Full : ReloadVerdict;

    public sealed record AlreadyQueued : ReloadVerdict;

    /// <summary>It is queued for removal, and what goes in would be lost with it.</summary>
    public sealed record QueuedForRemoval : ReloadVerdict;

    /// <summary>It is queued for an upgrade. The upgrade puts a new defense in its place, so a reload queued behind it has nothing left to fill.</summary>
    public sealed record QueuedForUpgrade : ReloadVerdict;

    public sealed record Blocked(string Reason) : ReloadVerdict;

    /// <summary>The home has none of what it takes.</summary>
    public sealed record NoneLeft(string ItemName) : ReloadVerdict;
}

/// <summary>Decides whether the game would take a reload. The game loads what there is, so one item left is enough.</summary>
public static class ReloadCheck
{
    public static ReloadVerdict Judge(Defense defense, Survey survey, Func<int, int> left)
    {
        if (defense.Supply is not { } supply) return new ReloadVerdict.NoSupply();
        if (supply.IsReloadQueued) return new ReloadVerdict.AlreadyQueued();
        if (defense.IsRemovalQueued) return new ReloadVerdict.QueuedForRemoval();
        if (defense.IsUpgradeQueued) return new ReloadVerdict.QueuedForUpgrade();
        if (supply.IsFull) return new ReloadVerdict.Full();
        if (supply.BlockedReason is { } reason) return new ReloadVerdict.Blocked(reason);
        if (RepairCheck.IsShortOfStaminaToStart(survey, out var needed)) return new ReloadVerdict.Blocked(Texts.TooTired.Say(survey.IsChinese, needed));
        if (left(supply.ItemId) <= 0) return new ReloadVerdict.NoneLeft(survey.MaterialName(supply.ItemId));

        return new ReloadVerdict.Allowed();
    }
}
