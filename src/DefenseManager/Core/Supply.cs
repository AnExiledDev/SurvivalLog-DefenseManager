namespace DefenseManager.Core;

/// <summary>
/// The ammo or fuel in a defense. ItemId is what it takes, and Needed how many of that item fill it up, counted the way
/// the game's Reload button counts: 0 is full, even when a box only partly used would still fit a few rounds.
/// BlockedReason is why the game would refuse a reload, null when it would allow one.
/// </summary>
public sealed record Supply(int ItemId, int Left, int Max, int Needed, bool IsReloadQueued = false, string? BlockedReason = null)
{
    private const float LowShare = 0.3f;

    public bool IsFull => Needed <= 0;

    /// <summary>Under 30%, where the game itself starts to warn (TowerDeviceComponent.IsSupplyLow).</summary>
    public bool IsLow => Left < Max * LowShare;

    /// <summary>
    /// How many items fill it up. Ammo that is used up round by round is counted in rounds. Anything else goes in as
    /// whole packs, so a gap smaller than a pack counts as full.
    /// </summary>
    public static int NeededFor(int left, int max, int perPack, bool isCountedInUnits)
    {
        var gap = max - left;

        if (gap <= 0) return 0;
        if (isCountedInUnits) return gap;

        return perPack > 0 ? gap / perPack : 1;
    }
}
