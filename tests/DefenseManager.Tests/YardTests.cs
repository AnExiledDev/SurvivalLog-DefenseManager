using DefenseManager.Core;
using Xunit;

namespace DefenseManager.Tests;

public class YardTests
{
    /// <summary>The game's square names do not run along the yard, so the columns must come from where squares stand.</summary>
    private static Yard Shuffled() => new(
        new[]
        {
            new YardSquare("HomeBuildingTowerPos09", 1, -18.325, 0, true, 0),
            new YardSquare("HomeBuildingTowerPos01", 1, -19.725, 0, true, 0),
            new YardSquare("HomeBuildingTowerPos40", 1, -19.025, 0, true, 0),
            new YardSquare("HomeBuildingTowerPos02", 2, -19.725, -0.7, false, 5),
        },
        new[] { new WallFeature(WallFeatureKind.Window, -19.375) });

    [Fact]
    public void Columns_run_left_to_right_by_position_not_by_the_number_in_the_name()
    {
        var yard = Shuffled();

        Assert.Equal(3, yard.Columns);
        Assert.Equal(2, yard.Rows);
        Assert.Equal(new GridPlace(1, 1), yard.PlaceOf(yard.Squares[1]));
        Assert.Equal(new GridPlace(1, 2), yard.PlaceOf(yard.Squares[2]));
        Assert.Equal(new GridPlace(1, 3), yard.PlaceOf(yard.Squares[0]));
        Assert.Equal(new GridPlace(2, 1), yard.PlaceOf(yard.Squares[3]));
    }

    [Fact]
    public void A_wall_feature_between_two_squares_sits_between_their_columns()
    {
        var yard = Shuffled();

        Assert.Equal(1.5, yard.ColumnAt(yard.Wall[0].X), 3);
    }

    /// <summary>
    /// A small copy of the Warehouse Manager's yard: it wraps round a corner of the house (top left, where x is low and
    /// z high), and the game's row numbers are bands that turn the corner, so one game row spans two lines of squares.
    /// </summary>
    internal static Yard Corner(IReadOnlyList<WallFeature>? wall = null) => new(CornerSquares(), wall ?? Array.Empty<WallFeature>());

    internal static YardSquare[] CornerSquares() => new[]
    {
        new YardSquare("WarehouseTowerPos01", 1, 1.4, 0, true, 0), new YardSquare("WarehouseTowerPos02", 2, 2.1, 0, false, 5),
        new YardSquare("WarehouseTowerPos03", 1, 0, -0.7, true, 0), new YardSquare("WarehouseTowerPos04", 1, 0.7, -0.7, true, 0),
        new YardSquare("WarehouseTowerPos05", 2, 1.4, -0.7, false, 5), new YardSquare("WarehouseTowerPos06", 2, 2.1, -0.7, false, 5),
        new YardSquare("WarehouseTowerPos07", 3, 0, -1.4, false, 9), new YardSquare("WarehouseTowerPos08", 3, 0.7, -1.4, false, 9),
        new YardSquare("WarehouseTowerPos09", 3, 1.4, -1.4, false, 9), new YardSquare("WarehouseTowerPos10", 3, 2.1, -1.4, false, 9),
    };

    [Fact]
    public void A_yard_round_a_corner_gets_a_row_for_each_line_of_squares_so_no_two_squares_share_a_place()
    {
        var yard = Corner();
        var places = yard.Squares.Select(yard.PlaceOf).ToList();

        Assert.Equal(3, yard.Rows);
        Assert.Equal(4, yard.Columns);
        Assert.Equal(places.Count, places.Distinct().Count());
        Assert.Equal(new GridPlace(1, 3), places[0]);
        Assert.Equal(new GridPlace(1, 4), places[1]);
        Assert.Equal(new GridPlace(2, 1), places[2]);
        Assert.False(yard.HasStraightRows);
    }

    [Fact]
    public void A_straight_yard_keeps_the_game_rows()
    {
        Assert.True(Shuffled().HasStraightRows);
    }

    [Fact]
    public void Row_1_is_the_side_by_the_house_whichever_way_the_yard_runs()
    {
        // The College Student's yard runs the same way as the Wage Slave's; this one runs the other way round.
        var yard = new Yard(new[] { new YardSquare("near", 1, 0, -3, true, 0), new YardSquare("far", 2, 0, -2.3, true, 0) }, Array.Empty<WallFeature>());

        Assert.Equal(new GridPlace(1, 1), yard.PlaceOf(yard.Squares[0]));
        Assert.Equal(new GridPlace(2, 1), yard.PlaceOf(yard.Squares[1]));
        Assert.True(yard.HasStraightRows);
    }

    [Fact]
    public void Only_the_doors_and_windows_in_the_wall_along_the_yard_are_kept()
    {
        // The Wage Slave's home: two rows of the yard, its door and window by the yard, and two windows at the far
        // side of the house.
        var squares = new[] { -30.925, -24.625, -18.325 }.SelectMany(x => new[] { new YardSquare("r1", 1, x, 4.58, true, 0), new YardSquare("r2", 2, x, 3.88, true, 0) }).ToList();
        var openings = new[]
        {
            new WallOpening(WallFeatureKind.Door, -21.15, 5.16),
            new WallOpening(WallFeatureKind.Window, -26.754, 5.16),
            new WallOpening(WallFeatureKind.Window, -44.48, 11.57),
            new WallOpening(WallFeatureKind.Window, -41.78, 19.842),
        };

        var wall = Yard.WallAlongTheYard(squares, openings);

        Assert.Equal(new[] { new WallFeature(WallFeatureKind.Window, -26.754), new WallFeature(WallFeatureKind.Door, -21.15) }, wall);
    }

    [Fact]
    public void Round_a_corner_only_the_window_on_the_house_side_of_row_1_is_in_the_wall()
    {
        // The others: a door by a lower row, a window past the end of row 1, one too far from it, and one out in the yard.
        var openings = new[]
        {
            new WallOpening(WallFeatureKind.Door, 0.35, -0.2),
            new WallOpening(WallFeatureKind.Window, 1.75, 0.5),
            new WallOpening(WallFeatureKind.Window, -3, 0.5),
            new WallOpening(WallFeatureKind.Window, 1.75, 3),
            new WallOpening(WallFeatureKind.Window, 2.0, -0.35),
        };

        var wall = Yard.WallAlongTheYard(CornerSquares(), openings);

        Assert.Equal(new[] { new WallFeature(WallFeatureKind.Window, 1.75) }, wall);
    }

    [Fact]
    public void A_defense_is_on_the_nearest_square_and_one_far_from_every_square_is_on_none()
    {
        var yard = Shuffled();

        Assert.Equal(new GridPlace(1, 2), yard.PlaceAt(new Spot(-19.1, 0.4, 0.1)));
        Assert.Equal(new GridPlace(2, 1), yard.PlaceAt(new Spot(-19.7, 0, -0.6)));
        Assert.Null(yard.PlaceAt(new Spot(-19.025, 0, 0.6)));
        Assert.Null(yard.PlaceAt(new Spot(-25, 0, 0)));
    }

    /// <summary>
    /// A 2x2 block of squares, 0.7 apart. Since 1.2 a defense can cover all four, and the game stands it at their
    /// middle, as near one square as another.
    /// </summary>
    public static Yard Block() => new(
        new[]
        {
            new YardSquare("a1", 1, 0, 0, true, 0), new YardSquare("a2", 1, 0.7, 0, true, 0),
            new YardSquare("b1", 2, 0, -0.7, true, 0), new YardSquare("b2", 2, 0.7, -0.7, true, 0),
        },
        Array.Empty<WallFeature>());

    [Fact]
    public void A_defense_on_four_squares_is_on_the_square_the_game_placed_it_from_and_covers_the_other_three()
    {
        var yard = Block();
        var gun = FakeGame.Def(1, x: 0.35, z: -0.35) with { Squares = new[] { "b2", "b1", "a2", "a1" } };

        Assert.Equal("b2", yard.AnchorOf(gun)?.Name);
        Assert.Equal(new[] { "b2", "b1", "a2", "a1" }, yard.SquaresOf(gun).Select(square => square.Name));
    }

    [Fact]
    public void Square_names_from_another_yard_are_skipped_and_with_none_left_the_nearest_square_counts()
    {
        var yard = Block();
        var mixed = FakeGame.Def(1, x: 0.35, z: -0.35) with { Squares = new[] { "elsewhere", "a2", "a1" } };
        var stranger = FakeGame.Def(2, x: 0.68, z: 0.02) with { Squares = new[] { "elsewhere", "far" } };

        Assert.Equal(new[] { "a2", "a1" }, yard.SquaresOf(mixed).Select(square => square.Name));
        Assert.Equal("a2", Assert.Single(yard.SquaresOf(stranger)).Name);
    }

    private static Yard Line(params double[] xs) => new(xs.Select((x, i) => new YardSquare($"s{i}", 1, x, 0, true, 0)).ToArray(), Array.Empty<WallFeature>());

    [Fact]
    public void A_square_exactly_at_the_match_distance_counts_and_one_further_does_not()
    {
        var yard = Line(0);

        Assert.Equal("s0", yard.SquareAt(new Spot(Yard.MatchDistance, 0, 0))?.Name);
        Assert.Equal("s0", yard.SquareAt(new Spot(0, 0, -Yard.MatchDistance))?.Name);
        Assert.Null(yard.SquareAt(new Spot(Yard.MatchDistance + 0.001, 0, 0)));
    }

    /// <summary>The squares are looked up by area now; a tie must still go the way it always has, to the later square.</summary>
    [Fact]
    public void Of_two_squares_as_near_the_later_one_counts()
    {
        Assert.Equal("s1", Line(-0.25, 0.25).SquareAt(new Spot(0, 0, 0))?.Name);
        Assert.Equal("s1", Line(0.25, -0.25).SquareAt(new Spot(0, 0, 0))?.Name);
    }

    /// <summary>Every spot over a big yard, cell edges included, lands where a check of every square puts it.</summary>
    [Fact]
    public void Looking_only_near_the_spot_finds_the_same_square_as_checking_every_square()
    {
        var squares = new List<YardSquare>();

        for (var row = 0; row < 12; row++)
        {
            for (var column = 0; column < 12; column++) squares.Add(new YardSquare($"r{row}c{column}", row + 1, -20 + column * 0.7, -row * 0.7, row < 4, 5));
        }

        var yard = new Yard(squares, Array.Empty<WallFeature>());

        for (var x = -21.0; x <= -11.0; x += 0.05)
        {
            for (var z = -9.0; z <= 1.0; z += 0.05)
            {
                var spot = new Spot(x, 0, z);

                Assert.Same(NearestOfAll(squares, spot), yard.SquareAt(spot));
            }
        }
    }

    [Fact]
    public void A_yard_far_from_the_middle_of_the_world_still_finds_its_squares()
    {
        var yard = Line(2e9, 2e9 + 0.7);

        Assert.Equal("s1", yard.SquareAt(new Spot(2e9 + 0.6, 0, 0))?.Name);
        Assert.Null(yard.SquareAt(new Spot(0, 0, 0)));
    }

    private static YardSquare? NearestOfAll(IReadOnlyList<YardSquare> squares, Spot spot)
    {
        YardSquare? nearest = null;
        var nearestDistance = Yard.MatchDistance * Yard.MatchDistance;

        foreach (var square in squares)
        {
            var distance = (square.X - spot.X) * (square.X - spot.X) + (square.Z - spot.Z) * (square.Z - spot.Z);

            if (distance > nearestDistance) continue;

            nearest = square;
            nearestDistance = distance;
        }

        return nearest;
    }

    [Fact]
    public void A_defense_with_no_square_names_is_on_the_nearest_square_or_on_none()
    {
        var yard = Block();

        Assert.Equal("b1", yard.AnchorOf(FakeGame.Def(1, x: 0.02, z: -0.66))?.Name);
        Assert.Null(yard.AnchorOf(FakeGame.Def(2, x: 5, z: 5)));
        Assert.Empty(yard.SquaresOf(FakeGame.Def(2, x: 5, z: 5)));
    }
}
