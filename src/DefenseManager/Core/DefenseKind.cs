using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// What every defense of one type shares: its level, what it does, and the level it upgrades to. Next is null at the top
/// of a line. Parts is what the upgrade takes on top of mending the defense, item id to count. BlockedReason is why the
/// game would refuse the upgrade whatever the player owns (the Defense level is too low, say), null when it would not.
/// PicksTargets says the player can choose who it attacks first.
/// </summary>
public sealed record DefenseKind(
    int ConfigId,
    int Tier,
    IReadOnlyList<Stat> Stats,
    NextLevel? Next = null,
    IReadOnlyDictionary<int, int>? Parts = null,
    string? BlockedReason = null,
    bool PicksTargets = false);

/// <summary>The level a defense upgrades to.</summary>
public sealed record NextLevel(string Name, string? Icon, IReadOnlyList<Stat> Stats);

/// <summary>One number the panel shows about a type. Key names its label on the page.</summary>
public sealed record Stat(string Key, double Value);

/// <summary>Whether a weapon is one made with the game's mod kit, and whether its attack goes where it aims.</summary>
public enum ModAttack
{
    None,
    Aimed,

    /// <summary>A chain starts at the nearest zombie, and a sweep hits everyone it passes.</summary>
    PicksItsOwn,
}

/// <summary>The numbers of one row of the game's tower table that say what a defense does.</summary>
public sealed record TowerRow
{
    public int Attack { get; init; }

    public float AttackInterval { get; init; }

    public float AttackRange { get; init; }

    public int BurstCount { get; init; }

    public int MaxHitTargets { get; init; }

    /// <summary>How the game picks who it attacks (TargetMode): 0 strikes whoever is in range, 1 and 2 aim at one zombie first.</summary>
    public int TargetMode { get; init; }

    /// <summary>Set for the weapons of mods made with the game's mod kit, which hit in shapes of their own.</summary>
    public ModAttack ModAttack { get; init; }

    /// <summary>Whether a weapon with this TargetMode aims at one zombie before it fires.</summary>
    public static bool IsAimMode(int targetMode) => targetMode is 1 or 2;

    /// <summary>
    /// Whether the player can choose who it attacks first. A strike that hits everyone in range has no first, and
    /// some mod kit weapons pick for themselves.
    /// </summary>
    public bool PicksTargets => Attack > 0 && AttackRange > 0 && ModAttack switch
    {
        ModAttack.None => IsAimMode(TargetMode) || MaxHitTargets > 0,
        ModAttack.Aimed => IsAimMode(TargetMode),
        _ => false,
    };

    public float HitSlowRatio { get; init; }

    public float HitMoveSlowRatio { get; init; }

    public float HitSlowSeconds { get; init; }

    public int CounterDamage { get; init; }

    public float PowerCostPerHit { get; init; }

    public int SupplyCapacity { get; init; }

    public float BurnDps { get; init; }

    public float BurnSeconds { get; init; }

    public float BlastRadius { get; init; }

    public float BlastDamage { get; init; }

    public float ZoneMoveSlow { get; init; }

    public float ZoneAttackSlow { get; init; }

    public float ZoneDps { get; init; }

    public float LureRadius { get; init; }

    public float LureChance { get; init; }

    public int LureMax { get; init; }

    public float LightRange { get; init; }

    public float LightDamageAmp { get; init; }
}

/// <summary>Picks the numbers worth showing for a type: only what it really does, so a wall shows no attack.</summary>
public static class DefenseStats
{
    private const int Percent = 100;

    public static IReadOnlyList<Stat> Of(TowerRow row)
    {
        var stats = new List<Stat>();

        void Add(string key, double value)
        {
            if (value > 0) stats.Add(new Stat(key, value));
        }

        Add("damage", row.Attack);

        if (row.Attack > 0)
        {
            Add("burst", row.BurstCount > 1 ? row.BurstCount : 0);
            Add("every", row.AttackInterval);
            Add("range", row.AttackRange);
            Add("targets", row.MaxHitTargets > 1 ? row.MaxHitTargets : 0);
        }

        Add("counter", row.CounterDamage);
        Add("slowMove", Share(row.HitMoveSlowRatio));
        Add("slowAttack", Share(row.HitSlowRatio));
        Add("slowTime", row.HitSlowSeconds);
        Add("burn", row.BurnDps);
        Add("burnTime", row.BurnSeconds);
        Add("blast", row.BlastDamage);
        Add("blastRange", row.BlastRadius);
        Add("zoneDamage", row.ZoneDps);
        Add("slowMove", Share(row.ZoneMoveSlow));
        Add("slowAttack", Share(row.ZoneAttackSlow));
        Add("lureRange", row.LureRadius);
        Add("lureChance", Share(row.LureChance));
        Add("lureMax", row.LureMax);
        Add("lightRange", row.LightRange);
        Add("lightDamage", Share(row.LightDamageAmp));
        Add("holds", row.SupplyCapacity);
        Add("powerPerHit", row.PowerCostPerHit);

        return stats;
    }

    private static double Share(float ratio) => ratio * Percent;
}
