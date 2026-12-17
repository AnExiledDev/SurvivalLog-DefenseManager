using System;
using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// Which defense type upgrades to which. The game upgrades a defense by taking it down and building the next level on
/// the same spot, with another type and a new instance id, so a setting filed under the old type is found again
/// through the levels below the new one. Two lines can lead to one level: Sandbags and Spike Barriers both end at the
/// Spiked Barricade.
/// </summary>
public sealed class UpgradeChain
{
    public static readonly UpgradeChain None = new(new Dictionary<int, int[]>(), new Dictionary<int, int[]>());

    private readonly Dictionary<int, int[]> _below;
    private readonly Dictionary<int, int[]> _others;

    private UpgradeChain(Dictionary<int, int[]> below, Dictionary<int, int[]> others)
    {
        _below = below;
        _others = others;
    }

    /// <summary>Each type with the type it upgrades to. 0 means no upgrade, like UpgradeToId in the tower table.</summary>
    public static UpgradeChain From(IEnumerable<(int From, int To)> upgrades)
    {
        var down = new Dictionary<int, List<int>>();
        var both = new Dictionary<int, List<int>>();

        foreach (var (from, to) in upgrades)
        {
            if (to == 0 || from == to) continue;

            Link(down, to, from);
            Link(both, to, from);
            Link(both, from, to);
        }

        var below = new Dictionary<int, int[]>();
        var others = new Dictionary<int, int[]>();

        foreach (var type in down.Keys) below[type] = Walk(type, down);

        foreach (var type in both.Keys) others[type] = Walk(type, both);

        return new UpgradeChain(below, others);
    }

    /// <summary>The levels a defense of this type may have been before it was upgraded, nearest first.</summary>
    public IReadOnlyList<int> Below(int configId) => _below.TryGetValue(configId, out var types) ? types : Array.Empty<int>();

    /// <summary>Every other level of this type's line, above and below it.</summary>
    public IReadOnlyList<int> Others(int configId) => _others.TryGetValue(configId, out var types) ? types : Array.Empty<int>();

    private static void Link(Dictionary<int, List<int>> links, int from, int to)
    {
        if (!links.TryGetValue(from, out var list)) links[from] = list = new List<int>();

        if (!list.Contains(to)) list.Add(to);
    }

    /// <summary>
    /// One step at a time, so nearer levels come first, and each step in id order. A type is listed once and never as
    /// its own level, so a table that loops still ends.
    /// </summary>
    private static int[] Walk(int start, Dictionary<int, List<int>> links)
    {
        var seen = new HashSet<int> { start };
        var found = new List<int>();
        var step = new List<int> { start };

        while (step.Count > 0)
        {
            var next = new List<int>();

            foreach (var type in step)
            {
                if (!links.TryGetValue(type, out var linked)) continue;

                foreach (var other in linked)
                {
                    if (seen.Add(other)) next.Add(other);
                }
            }

            next.Sort();
            found.AddRange(next);
            step = next;
        }

        return found.ToArray();
    }
}
