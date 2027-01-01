using DefenseManager.Core;
using Xunit;

namespace DefenseManager.Tests;

public class TargetPickerTests
{
    private const double Range = 100;
    private const long Nobody = TargetPicker.Nobody;

    private static readonly Spot Gun = new(0, 0, 0);

    private static TargetZombie Zombie(long id, double x, int health = 100, int max = 100, float speed = 1, bool crawler = false, bool cannotBeHit = false, double y = 0) =>
        new(id, new Spot(x, y, 0), health, max, speed, crawler, cannotBeHit);

    /// <summary>One zombie that wins each choice: 1 is nearest, 2 crawls, 3 is biggest, 4 is weakest, 5 is fastest.</summary>
    private static readonly TargetZombie[] Mixed =
    {
        Zombie(5, x: 9, speed: 4),
        Zombie(4, x: 8, health: 5),
        Zombie(3, x: 7, health: 300, max: 900),
        Zombie(2, x: 6, crawler: true),
        Zombie(1, x: 2),
    };

    private static long Aim(TargetZombie[] zombies, TargetPriority priority, long current = Nobody) =>
        new TargetPicker().Aim(zombies, Gun, Range, priority, current);

    private static List<long>? Hits(TargetZombie[] zombies, TargetPriority priority, int limit, long aimed = Nobody)
    {
        var hits = new List<long> { 99 };

        return new TargetPicker().TryPickHits(zombies, Gun, Range, priority, limit, aimed, hits) ? hits : null;
    }

    [Theory]
    [InlineData(TargetPriority.Nearest, 1)]
    [InlineData(TargetPriority.Crawlers, 2)]
    [InlineData(TargetPriority.Biggest, 3)]
    [InlineData(TargetPriority.Weakest, 4)]
    [InlineData(TargetPriority.Fastest, 5)]
    public void A_gun_aims_at_the_zombie_the_player_wants_dead_first(TargetPriority priority, long expected)
    {
        Assert.Equal(expected, Aim(Mixed, priority));
    }

    [Fact]
    public void A_zombie_out_of_range_is_never_picked_and_height_does_not_count()
    {
        Assert.Equal(Nobody, Aim(new[] { Zombie(1, x: 10.1, crawler: true) }, TargetPriority.Crawlers));
        Assert.Equal(2, Aim(new[] { Zombie(1, x: 10.1, crawler: true), Zombie(2, x: 10, y: 50) }, TargetPriority.Crawlers));
    }

    [Fact]
    public void With_no_crawler_in_range_the_nearest_zombie_is_next()
    {
        Assert.Equal(2, Aim(new[] { Zombie(1, x: 8), Zombie(2, x: 3) }, TargetPriority.Crawlers));
    }

    [Fact]
    public void A_gun_leaves_the_zombie_it_is_aiming_at_for_one_that_ranks_higher()
    {
        var zombies = new[] { Zombie(1, x: 2), Zombie(2, x: 9, crawler: true) };

        Assert.Equal(2, Aim(zombies, TargetPriority.Crawlers, current: 1));
    }

    [Theory]
    [InlineData(4.5, 1)]
    [InlineData(3.5, 2)]
    public void Between_two_that_rank_the_same_a_gun_only_turns_for_one_more_than_a_meter_closer(double other, long expected)
    {
        var zombies = new[] { Zombie(1, x: 5), Zombie(2, x: other) };

        Assert.Equal(expected, Aim(zombies, TargetPriority.Nearest, current: 1));
    }

    [Fact]
    public void Set_to_weakest_a_gun_finishes_the_zombie_it_has_then_moves_on()
    {
        var zombies = new[] { Zombie(1, x: 5, health: 60), Zombie(2, x: 5, health: 10) };

        Assert.Equal(1, Aim(zombies, TargetPriority.Weakest, current: 1));
        Assert.Equal(2, Aim(zombies, TargetPriority.Weakest, current: 77));
    }

    [Fact]
    public void A_strike_with_room_for_two_hits_the_two_that_rank_highest()
    {
        Assert.Equal(new long[] { 2, 1 }, Hits(Mixed, TargetPriority.Crawlers, limit: 2));
        Assert.Equal(new long[] { 3, 1 }, Hits(Mixed, TargetPriority.Biggest, limit: 2));
    }

    [Fact]
    public void The_zombie_a_gun_is_aimed_at_is_always_hit()
    {
        Assert.Equal(new long[] { 5, 2 }, Hits(Mixed, TargetPriority.Crawlers, limit: 2, aimed: 5));
        Assert.Equal(new long[] { 2, 1 }, Hits(Mixed, TargetPriority.Crawlers, limit: 2, aimed: 77));
    }

    [Fact]
    public void A_strike_that_reaches_everyone_in_range_is_left_to_the_game()
    {
        Assert.Null(Hits(Mixed, TargetPriority.Crawlers, limit: 5));
        Assert.Null(Hits(Mixed, TargetPriority.Crawlers, limit: 0));
    }

    [Fact]
    public void A_zombie_that_dodges_every_hit_of_a_defense_does_not_take_the_place_of_one_it_can_hit()
    {
        var zombies = new[] { Zombie(1, x: 1, crawler: true, cannotBeHit: true), Zombie(2, x: 4), Zombie(3, x: 5) };

        Assert.Equal(new long[] { 2, 3 }, Hits(zombies, TargetPriority.Crawlers, limit: 2));
    }

    [Theory]
    [InlineData(9008, true)]
    [InlineData(9109, true)]
    [InlineData(9110, true)]
    [InlineData(9001, false)]
    [InlineData(0, false)]
    public void Both_kinds_of_crawler_count_as_crawlers(int typeId, bool expected)
    {
        Assert.Equal(expected, CrawlerDodge.IsCrawler(typeId));
    }
}
