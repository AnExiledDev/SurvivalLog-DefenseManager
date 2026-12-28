using System;

namespace DefenseManager.Core;

/// <summary>
/// When to look through the home's storage again for the panel. Counting an item walks every container in the home, and
/// the panel redraws every second, so the counts are kept for a few seconds. A button press always counts again.
/// </summary>
public sealed class StockClock
{
    private static readonly TimeSpan Keep = TimeSpan.FromSeconds(4);

    private readonly Func<DateTime> _now;
    private DateTime? _readAt;

    public StockClock(Func<DateTime> now)
    {
        _now = now;
    }

    /// <summary>True when the counts are due, and then they count as read from now on.</summary>
    public bool IsDue()
    {
        var now = _now();

        // A clock set back would otherwise hold the old counts until it caught up.
        if (_readAt is { } readAt && now >= readAt && now - readAt < Keep) return false;

        _readAt = now;

        return true;
    }

    public void Forget() => _readAt = null;
}
