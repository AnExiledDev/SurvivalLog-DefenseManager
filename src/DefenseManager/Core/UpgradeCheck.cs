using System.Collections.Generic;
using System.Linq;

namespace DefenseManager.Core;

/// <summary>Whether a defense can be lined up for its upgrade now, and if not, the one reason why.</summary>
public abstract record UpgradeVerdict
{
    private UpgradeVerdict()
    {
    }

    public sealed record Allowed : UpgradeVerdict;

    /// <summary>Its line ends here, or the save's rules have no upgrades.</summary>
    public sealed record TopLevel : UpgradeVerdict;

    public sealed record AlreadyQueued : UpgradeVerdict;

    public sealed record QueuedForRemoval : UpgradeVerdict;

    /// <summary>A repair is queued, which would be paid for twice.</summary>
    public sealed record QueuedForRepair : UpgradeVerdict;

    public sealed record Blocked(string Reason) : UpgradeVerdict;

    public sealed record Short(IReadOnlyList<Need> Missing) : UpgradeVerdict;
}

/// <summary>Decides whether the game would take one defense's upgrade.</summary>
public static class UpgradeCheck
{
    public static UpgradeVerdict Judge(Defense defense, MaterialBudget budget, Survey survey)
    {
        if (survey.KindOf(defense) is not { Next: not null } kind) return new UpgradeVerdict.TopLevel();
        if (defense.IsUpgradeQueued) return new UpgradeVerdict.AlreadyQueued();
        if (defense.IsRemovalQueued) return new UpgradeVerdict.QueuedForRemoval();
        if (defense.IsRepairQueued) return new UpgradeVerdict.QueuedForRepair();
        if (kind.BlockedReason is { } reason) return new UpgradeVerdict.Blocked(reason);
        if (RepairCheck.IsShortOfStaminaToStart(survey, out var needed)) return new UpgradeVerdict.Blocked(Texts.TooTired.Say(survey.IsChinese, needed));

        var missing = budget.Missing(CostOf(defense, kind));

        if (missing.Count > 0) return new UpgradeVerdict.Short(missing.Select(entry => new Need(entry.Key, survey.MaterialName(entry.Key), entry.Value)).ToList());

        return new UpgradeVerdict.Allowed();
    }

    /// <summary>The parts of the next level and the repair of what is missing now, as the game charges them together (TowerUpgradeRules.BuildCost).</summary>
    public static IReadOnlyDictionary<int, int> CostOf(Defense defense, DefenseKind? kind)
    {
        if (kind?.Parts is not { Count: > 0 } parts) return defense.Cost;
        if (defense.Cost.Count == 0) return parts;

        var cost = new Dictionary<int, int>();

        foreach (var (itemId, count) in parts) cost[itemId] = count;
        foreach (var (itemId, count) in defense.Cost) cost[itemId] = cost.GetValueOrDefault(itemId) + count;

        return cost;
    }
}
