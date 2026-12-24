using System.Collections.Generic;
using System.Linq;

namespace DefenseManager.Core;

/// <summary>The squares picked on the game's Layout screen, and its Buy, which takes every picked square.</summary>
public interface IPickedSquares
{
    IReadOnlyList<string> Picked { get; }

    void Clear();

    /// <summary>Picks a square the way a click does. The game may refuse it.</summary>
    void Pick(string square);

    void BuyPicked();

    bool IsOwned(string square);

    /// <summary>Makes these the picked squares, with none of the checks a click runs.</summary>
    void Restore(IReadOnlyList<string> squares);
}

/// <summary>
/// Buys one square and leaves the player's own picks as they were, also when the game refuses the square or a call
/// fails. The picks go back without a click's checks: those compare against the points left after the buy, so they
/// would drop picks the game itself keeps.
/// </summary>
public static class SquareBuy
{
    public static bool Buy(IPickedSquares squares, string square)
    {
        var playersPicks = squares.Picked;
        var isBought = false;

        try
        {
            squares.Clear();
            squares.Pick(square);

            if (squares.Picked.Contains(square)) squares.BuyPicked();

            isBought = squares.IsOwned(square);

            return isBought;
        }
        finally
        {
            squares.Restore(isBought ? playersPicks.Where(picked => picked != square).ToList() : playersPicks);
        }
    }
}
