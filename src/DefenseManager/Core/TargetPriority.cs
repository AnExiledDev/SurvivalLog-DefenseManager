using System;
using System.Linq;

namespace DefenseManager.Core;

/// <summary>Which zombie in range a defense attacks first.</summary>
public enum TargetPriority
{
    /// <summary>Hands off: the game picks, as if the mod were not there. Shown to the player as "Default".</summary>
    GameDefault,

    Nearest,

    /// <summary>Crawlers and armored crawlers before anything that walks.</summary>
    Crawlers,

    /// <summary>The highest full health, whatever it has left.</summary>
    Biggest,

    /// <summary>The least health left.</summary>
    Weakest,

    Fastest,
}

/// <summary>The names a target choice goes by: on the panel, and in the config and settings files.</summary>
public static class TargetPriorities
{
    private static readonly TargetPriority[] All =
    {
        TargetPriority.GameDefault, TargetPriority.Nearest, TargetPriority.Crawlers, TargetPriority.Biggest, TargetPriority.Weakest, TargetPriority.Fastest,
    };

    /// <summary>Every name the config's DefaultTarget accepts, the default first.</summary>
    public static readonly string[] ConfigNames = All.Select(ConfigName).ToArray();

    public static string Label(TargetPriority priority, bool isChinese = false) => priority switch
    {
        TargetPriority.GameDefault => Texts.GameDefault.Pick(isChinese),
        TargetPriority.Nearest => Texts.NearestFirst.Pick(isChinese),
        TargetPriority.Crawlers => Texts.CrawlersFirst.Pick(isChinese),
        TargetPriority.Biggest => Texts.BiggestFirst.Pick(isChinese),
        TargetPriority.Weakest => Texts.WeakestFirst.Pick(isChinese),
        TargetPriority.Fastest => Texts.FastestFirst.Pick(isChinese),
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "unknown target priority"),
    };

    public static string ConfigName(TargetPriority priority) => priority switch
    {
        TargetPriority.GameDefault => "Default",
        TargetPriority.Nearest => "Nearest",
        TargetPriority.Crawlers => "Crawlers",
        TargetPriority.Biggest => "Biggest",
        TargetPriority.Weakest => "Weakest",
        TargetPriority.Fastest => "Fastest",
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "unknown target priority"),
    };

    /// <summary>The choice a config or settings-file name stands for, case aside; null for anything else.</summary>
    public static TargetPriority? Parse(string? name)
    {
        var trimmed = name?.Trim();

        return All.Where(priority => string.Equals(ConfigName(priority), trimmed, StringComparison.OrdinalIgnoreCase)).Select(priority => (TargetPriority?)priority).FirstOrDefault();
    }
}
