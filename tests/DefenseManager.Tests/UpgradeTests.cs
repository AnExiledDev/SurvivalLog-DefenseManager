using DefenseManager.Core;
using Xunit;
using static DefenseManager.Tests.FakeGame;

namespace DefenseManager.Tests;

/// <summary>Upgrades: what a type does, what its next level costs, and what an upgrade press does.</summary>
public class UpgradeTests
{
    private static FakeGame Yard(int wood, DefenseKind? kind = null) =>
        new() { Stock = { [Wood] = wood }, Kinds = { [36001] = kind ?? Upgradable() }, Defenses = { Def(1, cur: 100), Def(2, x: 1, cost: Cost((Wood, 3), (Nail, 1))) } };

    [Fact]
    public void Upgrade_has_the_character_upgrade_that_defense()
    {
        var game = Yard(wood: 4);

        Assert.Equal(new DefenseOutcome.Queued(Job.Upgrade, "Defense 1"), DefenseRun.Upgrade(game, 1));
        Assert.Equal(new long[] { 1 }, game.Upgrading);
    }

    [Fact]
    public void An_upgrade_of_a_damaged_defense_costs_its_repair_too()
    {
        var game = Yard(wood: 5);

        Assert.Equal("Can't upgrade Defense 2: Needs 2 more Wood and 1 more Item 2.", OutcomeMessage.Describe(DefenseRun.Upgrade(game, 2)));

        game.Stock[Wood] = 7;
        game.Stock[Nail] = 1;

        Assert.Equal(new DefenseOutcome.Queued(Job.Upgrade, "Defense 2"), DefenseRun.Upgrade(game, 2));
    }

    [Fact]
    public void A_queued_upgrade_keeps_its_materials_from_the_next_one()
    {
        var game = Yard(wood: 7);

        DefenseRun.Upgrade(game, 1);

        Assert.IsType<UpgradeVerdict.Short>(Assert.IsType<DefenseOutcome.UpgradeRefused>(DefenseRun.Upgrade(game, 2)).Verdict);
        Assert.Equal(new long[] { 1 }, game.Upgrading);
    }

    [Fact]
    public void A_wave_and_the_reason_the_game_gives_both_stop_an_upgrade()
    {
        var wave = Yard(wood: 9);
        wave.IsWaveLocked = true;

        Assert.IsNotType<DefenseOutcome.Queued>(DefenseRun.Upgrade(wave, 1));
        Assert.Empty(wave.Upgrading);

        var blocked = Yard(wood: 9, Upgradable(blocked: "Needs Defense level 3"));

        Assert.Equal("Can't upgrade Defense 1: Needs Defense level 3.", OutcomeMessage.Describe(DefenseRun.Upgrade(blocked, 1)));
        Assert.Empty(blocked.Upgrading);
    }

    [Fact]
    public void The_top_of_a_line_and_a_type_the_game_did_not_describe_can_not_be_upgraded()
    {
        var top = Yard(wood: 9, new DefenseKind(36001, 3, Array.Empty<Stat>()));
        var unknown = new FakeGame { Defenses = { Def(1) } };

        Assert.Equal("Defense 1 can't be upgraded.", OutcomeMessage.Describe(DefenseRun.Upgrade(top, 1)));
        Assert.Equal("Defense 1 can't be upgraded.", OutcomeMessage.Describe(DefenseRun.Upgrade(unknown, 1)));
    }

    [Fact]
    public void A_queued_repair_or_removal_holds_the_upgrade_back()
    {
        var game = Yard(wood: 99);
        game.Stock[Nail] = 9;

        DefenseRun.Repair(game, 2);
        DefenseRun.Remove(game, 1);

        Assert.Equal(new DefenseOutcome.UpgradeRefused("Defense 2", new UpgradeVerdict.QueuedForRepair()), DefenseRun.Upgrade(game, 2));
        Assert.Equal(new DefenseOutcome.UpgradeRefused("Defense 1", new UpgradeVerdict.QueuedForRemoval()), DefenseRun.Upgrade(game, 1));
        Assert.Empty(game.Upgrading);
    }

    [Fact]
    public void A_queued_upgrade_keeps_the_defense_from_being_repaired_or_removed()
    {
        var game = Yard(wood: 99);
        game.Stock[Nail] = 9;
        game.Defenses.Add(Def(3, x: 2, cur: 0, broken: true));

        DefenseRun.Upgrade(game, 2);
        DefenseRun.Upgrade(game, 3);

        Assert.Equal("Defense 2 is already queued for an upgrade.", OutcomeMessage.Describe(DefenseRun.Repair(game, 2)));
        Assert.Equal("Defense 2 is already queued for an upgrade.", OutcomeMessage.Describe(DefenseRun.Remove(game, 2)));
        Assert.Equal("Nothing cleared. Kept 1 already queued for an upgrade.", OutcomeMessage.Describe(DefenseRun.ClearBroken(game)));
        Assert.Empty(game.Removing);
    }

    [Fact]
    public void A_wall_shows_no_attack_and_a_gun_shows_what_it_does()
    {
        Assert.Empty(DefenseStats.Of(new TowerRow { AttackInterval = 2, AttackRange = 3, MaxHitTargets = 4 }));

        var gun = DefenseStats.Of(new TowerRow { Attack = 25, BurstCount = 3, AttackInterval = 1, AttackRange = 6, MaxHitTargets = 1, SupplyCapacity = 150 });

        Assert.Equal(new[] { new Stat("damage", 25), new Stat("burst", 3), new Stat("every", 1), new Stat("range", 6), new Stat("holds", 150) }, gun);
    }

    [Fact]
    public void A_share_is_shown_as_a_percentage()
    {
        var wire = DefenseStats.Of(new TowerRow { ZoneDps = 4, ZoneMoveSlow = 0.5f });

        Assert.Equal(new[] { new Stat("zoneDamage", 4), new Stat("slowMove", 50) }, wire);
    }

    [Fact]
    public void Every_stat_has_a_label_on_the_page()
    {
        // One of each number a tower row has, so no key can be sent without words for it.
        var row = new TowerRow
        {
            Attack = 2, AttackInterval = 2, AttackRange = 2, BurstCount = 2, MaxHitTargets = 2, HitSlowRatio = 1, HitMoveSlowRatio = 1, HitSlowSeconds = 2, CounterDamage = 2,
            PowerCostPerHit = 2, SupplyCapacity = 2, BurnDps = 2, BurnSeconds = 2, BlastRadius = 2, BlastDamage = 2, ZoneMoveSlow = 1, ZoneAttackSlow = 1, ZoneDps = 2,
            LureRadius = 2, LureChance = 1, LureMax = 2, LightRange = 2, LightDamageAmp = 1,
        };
        var words = Texts.Page.Select(word => word.Key).ToHashSet();

        Assert.All(DefenseStats.Of(row), stat => Assert.Contains("stat_" + stat.Key, words));
    }
}
