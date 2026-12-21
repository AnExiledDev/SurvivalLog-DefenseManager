using DefenseManager.Core;
using Xunit;

namespace DefenseManager.Tests;

public class AgentCacheTests
{
    private sealed record Part(string Name);

    private static readonly GameLoad FirstLoad = new(1, 1);

    [Fact]
    public void A_part_seen_in_a_read_is_kept_for_the_next()
    {
        var cache = new AgentCache<Part>();
        var trap = new Part("trap");

        cache.Begin(FirstLoad, 7);
        cache.Keep(10, trap);
        cache.End();
        cache.Begin(FirstLoad, 7);

        Assert.Same(trap, cache.Find(10));
    }

    /// <summary>A defense that was sold or broken must not hold on to the game's object.</summary>
    [Fact]
    public void A_part_not_seen_in_a_read_is_dropped_at_its_end()
    {
        var cache = new AgentCache<Part>();

        cache.Begin(FirstLoad, 7);
        cache.Keep(10, new Part("trap"));
        cache.Keep(11, new Part("coil"));
        cache.End();

        cache.Begin(FirstLoad, 7);
        cache.Find(11);
        cache.End();

        cache.Begin(FirstLoad, 7);

        Assert.Null(cache.Find(10));
        Assert.NotNull(cache.Find(11));
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void A_new_part_kept_in_a_read_is_not_dropped_at_its_end()
    {
        var cache = new AgentCache<Part>();

        cache.Begin(FirstLoad, 7);
        cache.Keep(10, new Part("trap"));
        cache.End();

        cache.Begin(FirstLoad, 7);
        cache.Find(10);
        cache.Keep(12, new Part("wall"));
        cache.End();

        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Keeping_a_part_under_a_kept_key_replaces_it()
    {
        var cache = new AgentCache<Part>();
        var reused = new Part("new trap");

        cache.Begin(FirstLoad, 7);
        cache.Keep(10, new Part("old trap"));
        cache.Keep(10, reused);
        cache.End();
        cache.Begin(FirstLoad, 7);

        Assert.Same(reused, cache.Find(10));
    }

    /// <summary>A new load or new tables can put a different object at the same address.</summary>
    [Fact]
    public void A_new_load_or_new_tables_drop_every_part()
    {
        var cache = new AgentCache<Part>();

        cache.Begin(FirstLoad, 7);
        cache.Keep(10, new Part("trap"));
        cache.End();
        cache.Begin(new GameLoad(1, 2), 7);

        Assert.Null(cache.Find(10));

        cache.Keep(10, new Part("trap"));
        cache.End();
        cache.Begin(new GameLoad(1, 2), 8);

        Assert.Null(cache.Find(10));
    }

    [Fact]
    public void Clear_drops_every_part()
    {
        var cache = new AgentCache<Part>();

        cache.Begin(FirstLoad, 7);
        cache.Keep(10, new Part("trap"));
        cache.Clear();

        Assert.Equal(0, cache.Count);
        Assert.Null(cache.Find(10));
    }
}

public class MemoTests
{
    [Fact]
    public void The_answer_is_kept_until_what_it_was_worked_out_from_changes()
    {
        var memo = new Memo<(int Current, int Max), bool>();

        Assert.False(memo.TryGet((5, 10), out _));

        memo.Keep((5, 10), true);

        Assert.True(memo.TryGet((5, 10), out var kept));
        Assert.True(kept);
        Assert.False(memo.TryGet((6, 10), out _));
    }

    [Fact]
    public void A_forgotten_answer_is_worked_out_again()
    {
        var memo = new Memo<int, string>();

        memo.Keep(5, "five");
        memo.Forget();

        Assert.False(memo.TryGet(5, out _));
    }
}
