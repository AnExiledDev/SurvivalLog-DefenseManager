using System.Collections.Generic;
using DefenseManager.Core;
using GameCore.HotUpdate.Battle.Logic;

namespace DefenseManager.Adapters;

/// <summary>The Layout screen's picked squares in the running game.</summary>
internal sealed class LayoutPicks : IPickedSquares
{
    private readonly TowerRingUnlockManager _rings;

    public LayoutPicks(TowerRingUnlockManager rings) => _rings = rings;

    public IReadOnlyList<string> Picked
    {
        get
        {
            var squares = new List<string>();

            foreach (var picked in _rings._picked) squares.Add(picked);

            return squares;
        }
    }

    public void Clear() => _rings.ClearPicked();

    public void Pick(string square) => _rings.OnPickToggle(square);

    public void BuyPicked() => _rings.OnPickBuy();

    public bool IsOwned(string square) => AreaUnlockConstants.IsSlotUnlocked(square);

    public void Restore(IReadOnlyList<string> squares)
    {
        _rings._picked.Clear();

        foreach (var square in squares) _rings._picked.Add(square);

        _rings.NotifyPickChanged();
    }
}
