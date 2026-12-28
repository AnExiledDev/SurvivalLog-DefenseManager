using System;
using System.Collections.Generic;
using DefenseManager.Core;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace DefenseManager.Adapters;
/// <summary>
/// What the game's tower table says a defense does, and its ammo or fuel. The numbers of a type never change while the
/// tables stay loaded, so each row is worked out once.
/// </summary>
internal sealed class GameTowers
{
    private readonly RowCache<TableKey, TowerFacts> _towers = new();
    private readonly Dictionary<int, bool> _isCountedInUnits = new();

    public void Follow(TableKey tables)
    {
        if (_towers.Follow(tables)) _isCountedInUnits.Clear();
    }

    /// <summary>Null for a defense with no row in the tower table.</summary>
    public TowerFacts? Of(ConfigManager config, int configId)
    {
        if (_towers.TryGet(configId, out var known)) return known;

        var rows = config._Config_TowerDevice_Dict;
        var row = rows != null && rows.TryGetValue(configId, out var found) ? found : null;

        return _towers.Add(configId, row == null ? null : new TowerFacts(row.Tier, DefenseStats.Of(RowOf(row)), PartsOf(row)));
    }

    /// <summary>The ammo or fuel in the defense now, null when it takes none. Whether a reload is queued or refused is the caller's to add.</summary>
    public Supply? SupplyOf(TowerDeviceComponent? device)
    {
        if (device == null) return null;

        var itemId = device.SupplyItemId;
        var max = device.SupplyCapacity;

        if (itemId <= 0 || max <= 0) return null;

        var left = device.SupplyRemaining;

        return new Supply(itemId, left, max, Supply.NeededFor(left, max, device.SupplyPerPack, IsCountedInUnits(itemId)));
    }

    /// <summary>How much of a defense's ammo or fuel there is to load, counted the way its Reload button does.</summary>
    public static int CountHave(TowerDeviceComponent device)
    {
        device.GetReloadNeedAndHave(out _, out var have);

        return have;
    }

    private bool IsCountedInUnits(int itemId)
    {
        if (!_isCountedInUnits.TryGetValue(itemId, out var isUnits)) _isCountedInUnits[itemId] = isUnits = TowerSupplyUnits.IsUnitItem(itemId);

        return isUnits;
    }

    /// <summary>The table lists an item once for each one needed.</summary>
    private static IReadOnlyDictionary<int, int> PartsOf(Config_TowerDevice row)
    {
        var parts = new Dictionary<int, int>();
        var ids = row.UpgradeMaterials;

        for (var i = 0; ids != null && i < ids.Count; i++) parts[ids[i]] = parts.GetValueOrDefault(ids[i]) + 1;

        return parts;
    }

    private static TowerRow RowOf(Config_TowerDevice row) => new()
    {
        Attack = row.Attack,
        AttackInterval = row.AttackInterval,
        AttackRange = row.AttackRange,
        BurstCount = row.BurstCount,
        MaxHitTargets = row.MaxHitTargets,
        HitSlowRatio = row.HitSlowRatio,
        HitMoveSlowRatio = row.HitMoveSlowRatio,
        HitSlowSeconds = row.HitSlowSeconds,
        CounterDamage = row.CounterDamage,
        PowerCostPerHit = row.PowerCostPerHit,
        SupplyCapacity = row.SupplyCapacity,
        BurnDps = row.BurnDps,
        BurnSeconds = row.BurnSeconds,
        BlastRadius = row.BlastRadius,
        BlastDamage = row.BlastDamage,
        ZoneMoveSlow = row.ZoneMoveSlow,
        ZoneAttackSlow = row.ZoneAttackSlow,
        ZoneDps = row.ZoneDps,
        LureRadius = row.LureRadius,
        LureChance = row.LureChance,
        LureMax = row.LureMax,
        LightRange = row.LightRange,
        LightDamageAmp = row.LightDamageAmp,
    };
}

/// <summary>What the tower table says of one type. Parts is what upgrading it takes, item id to count.</summary>
internal sealed record TowerFacts(int Tier, IReadOnlyList<Stat> Stats, IReadOnlyDictionary<int, int> Parts);
