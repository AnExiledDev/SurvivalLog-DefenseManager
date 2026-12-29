using DefenseManager.Core;
using Xunit;
using static DefenseManager.Tests.FakeGame;

namespace DefenseManager.Tests;

/// <summary>Ammo and fuel: what is missing, when it is low, and what a reload press does.</summary>
public class SupplyTests
{
    [Theory]
    [InlineData(20, 20, 20, true, 0)]
    [InlineData(17, 20, 20, true, 3)]
    [InlineData(21, 20, 20, true, 0)]
    [InlineData(150, 150, 50, false, 0)]
    [InlineData(101, 150, 50, false, 0)]
    [InlineData(100, 150, 50, false, 1)]
    [InlineData(0, 150, 50, false, 3)]
    [InlineData(0, 10, 0, false, 1)]
    public void What_fills_a_defense_is_counted_in_rounds_or_in_whole_packs(int left, int max, int perPack, bool isCountedInUnits, int needed)
    {
        Assert.Equal(needed, Supply.NeededFor(left, max, perPack, isCountedInUnits));
    }

    [Fact]
    public void Low_starts_under_thirty_percent()
    {
        Assert.False(new Supply(1, 6, 20, 14).IsLow);
        Assert.True(new Supply(1, 5, 20, 15).IsLow);
    }

    [Fact]
    public void Reload_has_the_character_fill_that_defense()
    {
        var game = new FakeGame { Stock = { [Nail] = 1 }, Defenses = { Gun(1), Gun(2) } };

        Assert.Equal(new DefenseOutcome.Queued(Job.Reload, "Gun 2"), DefenseRun.Reload(game, 2));
        Assert.Equal(new long[] { 2 }, game.Reloading);
    }

    [Fact]
    public void A_wave_does_not_stop_a_reload_but_being_away_does()
    {
        var game = new FakeGame { IsWaveLocked = true, Stock = { [Nail] = 9 }, Defenses = { Gun(1) } };

        Assert.Equal(new DefenseOutcome.Queued(Job.Reload, "Gun 1"), DefenseRun.Reload(game, 1));

        var away = new FakeGame { IsHome = false, Stock = { [Nail] = 9 }, Defenses = { Gun(1) } };

        Assert.IsNotType<DefenseOutcome.Queued>(DefenseRun.Reload(away, 1));
        Assert.Empty(away.Reloading);
    }

    [Fact]
    public void A_reload_that_can_not_go_ahead_says_why_and_queues_nothing()
    {
        var game = new FakeGame { Stock = { [Nail] = 9 }, Defenses = { Def(1), Gun(2, needed: 0), Gun(3, blocked: "No."), Gun(4, item: Wood) } };

        string? Said(long id) => OutcomeMessage.Describe(DefenseRun.Reload(game, id));

        Assert.Equal("Defense 1 needs no ammo or fuel.", Said(1));
        Assert.Equal("Gun 2 is full.", Said(2));
        Assert.Equal("Can't reload Gun 3: No.", Said(3));
        Assert.Equal("You have run out of Item 1.", Said(4));
        Assert.Equal(new DefenseOutcome.Gone(), DefenseRun.Reload(game, 99));
        Assert.Empty(game.Reloading);
    }

    [Fact]
    public void A_reload_already_queued_or_on_a_defense_coming_down_is_not_queued_again()
    {
        var game = new FakeGame { Stock = { [Nail] = 90 }, Defenses = { Gun(1), Gun(2) } };

        DefenseRun.Reload(game, 1);
        DefenseRun.Remove(game, 2);

        Assert.Equal("Gun 1 is already queued for a reload.", OutcomeMessage.Describe(DefenseRun.Reload(game, 1)));
        Assert.Equal(new DefenseOutcome.ReloadRefused("Gun 2", new ReloadVerdict.QueuedForRemoval()), DefenseRun.Reload(game, 2));
        Assert.Equal(new long[] { 1 }, game.Reloading);
    }

    [Fact]
    public void A_defense_waiting_for_its_upgrade_takes_no_reload()
    {
        var game = new FakeGame { Stock = { [Nail] = 90, [Wood] = 9 }, Kinds = { [36001] = Upgradable() }, Defenses = { Gun(1), Gun(2, x: 1) } };

        DefenseRun.Upgrade(game, 1);

        Assert.Equal(new long[] { 1 }, game.Upgrading);
        Assert.Equal("Gun 1 is already queued for an upgrade.", OutcomeMessage.Describe(DefenseRun.Reload(game, 1)));
        Assert.Empty(game.Reloading);

        DefenseRun.ReloadAll(game);

        Assert.Equal(new long[] { 2 }, game.Reloading);
    }

    [Fact]
    public void Reload_all_with_only_an_upgrade_waiting_says_why_it_did_nothing()
    {
        var game = new FakeGame { Stock = { [Nail] = 90, [Wood] = 9 }, Kinds = { [36001] = Upgradable() }, Defenses = { Gun(1) } };

        DefenseRun.Upgrade(game, 1);

        Assert.Contains("Upgrade queued: let it finish or cancel it first", OutcomeMessage.Describe(DefenseRun.ReloadAll(game)));
        Assert.Empty(game.Reloading);
    }

    [Fact]
    public void A_tired_character_does_not_start_a_reload()
    {
        var game = new FakeGame { Stamina = new RepairStamina(4, 10), Stock = { [Nail] = 9 }, Defenses = { Gun(1) } };

        Assert.Equal("Can't reload Gun 1: Not enough stamina (needs 10).", OutcomeMessage.Describe(DefenseRun.Reload(game, 1)));
    }

    [Fact]
    public void Reload_all_goes_to_the_nearest_first_and_stops_where_the_ammo_does()
    {
        // Five nails fill the nearest, the last one goes into the next, and none is left for the third.
        var game = new FakeGame { Stock = { [Nail] = 6 }, Defenses = { Gun(1, x: 9), Gun(2, x: 1), Gun(3, x: 5), Gun(4, x: 0, needed: 0) } };

        var outcome = DefenseRun.ReloadAll(game);

        Assert.Equal(new long[] { 2, 3 }, game.Reloading);
        Assert.Equal("Reloading 2 defenses. You have run out of Nail.", OutcomeMessage.Describe(outcome));
    }

    [Fact]
    public void Reload_all_leaves_what_a_queued_reload_will_use()
    {
        var game = new FakeGame { Stock = { [Nail] = 5 }, Defenses = { Gun(1), Gun(2, x: 1) } };

        DefenseRun.Reload(game, 1);

        Assert.Equal("Already reloading: 1 reload still queued. You have run out of Nail.", OutcomeMessage.Describe(DefenseRun.ReloadAll(game)));
        Assert.Equal(new long[] { 1 }, game.Reloading);
    }

    [Fact]
    public void Reload_all_with_every_defense_full_says_so()
    {
        var game = new FakeGame { Defenses = { Def(1), Gun(2, needed: 0) } };

        Assert.Equal("Every defense is full.", OutcomeMessage.Describe(DefenseRun.ReloadAll(game)));
    }

    [Fact]
    public void Reload_all_never_trades_actions_the_player_queued_for_reloads()
    {
        var game = new FakeGame { StartClearsQueue = true, Running = { Eating }, Stock = { [Nail] = 9 }, Defenses = { Gun(1) } };

        Assert.Equal(new DefenseOutcome.QueueBusy(), DefenseRun.ReloadAll(game));
        Assert.Equal(new DefenseOutcome.QueueBusy(), DefenseRun.Reload(game, 1));
        Assert.Equal(new[] { Walking, Eating }, game.Running);
    }

    [Fact]
    public void The_storage_is_counted_again_after_four_seconds_or_when_told()
    {
        var now = new DateTime(2026, 1, 1);
        var clock = new StockClock(() => now);

        Assert.True(clock.IsDue());

        now = now.AddSeconds(3);
        Assert.False(clock.IsDue());

        now = now.AddSeconds(1);
        Assert.True(clock.IsDue());
        Assert.False(clock.IsDue());

        clock.Forget();
        Assert.True(clock.IsDue());

        now = now.AddHours(-1);
        Assert.True(clock.IsDue());
    }
}
