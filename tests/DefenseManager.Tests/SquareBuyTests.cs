using DefenseManager.Core;
using Xunit;

namespace DefenseManager.Tests;

public class SquareBuyTests
{
    [Fact]
    public void Buying_a_square_buys_only_that_one_and_keeps_the_picks()
    {
        var layout = new FakeLayout(points: 200, "A", "B");

        Assert.True(SquareBuy.Buy(layout, "X"));

        Assert.Equal(new[] { "X" }, layout.Owned);
        Assert.Equal(new[] { "A", "B" }, layout.Picked);
    }

    [Fact]
    public void Picks_the_player_can_no_longer_afford_stay_picked()
    {
        var layout = new FakeLayout(points: 100, "A", "B") { Costs = { ["A"] = 60, ["B"] = 30, ["X"] = 30 } };

        Assert.True(SquareBuy.Buy(layout, "X"));

        Assert.Equal(70, layout.Points);
        Assert.Equal(new[] { "A", "B" }, layout.Picked);
        Assert.Equal(0, layout.Refusals);
    }

    [Fact]
    public void A_bought_square_that_was_picked_is_no_longer_picked()
    {
        var layout = new FakeLayout(points: 200, "A", "X");

        Assert.True(SquareBuy.Buy(layout, "X"));

        Assert.Equal(new[] { "A" }, layout.Picked);
    }

    [Fact]
    public void A_refused_square_leaves_every_pick_as_it_was()
    {
        var layout = new FakeLayout(points: 5, "A", "X");

        Assert.False(SquareBuy.Buy(layout, "X"));

        Assert.Empty(layout.Owned);
        Assert.Equal(new[] { "A", "X" }, layout.Picked);
    }

    [Theory]
    [InlineData(nameof(IPickedSquares.Pick))]
    [InlineData(nameof(IPickedSquares.BuyPicked))]
    [InlineData(nameof(IPickedSquares.IsOwned))]
    public void A_game_call_that_throws_leaves_every_pick_as_it_was(string failing)
    {
        var layout = new FakeLayout(points: 200, "A", "X") { Failing = failing };

        Assert.Throws<InvalidOperationException>(() => SquareBuy.Buy(layout, "X"));

        Assert.Equal(new[] { "A", "X" }, layout.Picked);
    }

    /// <summary>Picks and buys by the game's rules: a click checks the points left, and Buy takes every picked square.</summary>
    private sealed class FakeLayout : IPickedSquares
    {
        private readonly List<string> _picked;

        public FakeLayout(int points, params string[] picked)
        {
            Points = points;
            _picked = picked.ToList();
        }

        public Dictionary<string, int> Costs { get; } = new();

        public List<string> Owned { get; } = new();

        public int Points { get; private set; }

        public int Refusals { get; private set; }

        public string? Failing { get; init; }

        public IReadOnlyList<string> Picked => _picked.ToList();

        public void Clear() => _picked.Clear();

        public void Pick(string square)
        {
            FailIf(nameof(Pick));

            if (_picked.Remove(square)) return;

            if (_picked.Sum(CostOf) + CostOf(square) > Points) Refusals++;
            else _picked.Add(square);
        }

        public void BuyPicked()
        {
            FailIf(nameof(BuyPicked));

            Points -= _picked.Sum(CostOf);
            Owned.AddRange(_picked);
            _picked.Clear();
        }

        public bool IsOwned(string square)
        {
            FailIf(nameof(IsOwned));

            return Owned.Contains(square);
        }

        public void Restore(IReadOnlyList<string> squares)
        {
            _picked.Clear();
            _picked.AddRange(squares);
        }

        private int CostOf(string square) => Costs.TryGetValue(square, out var cost) ? cost : 10;

        private void FailIf(string call)
        {
            if (Failing == call) throw new InvalidOperationException(call);
        }
    }
}
