using System;
using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>A living zombie as a defense sees it. CannotBeHit is for a zombie that dodges every hit of that defense.</summary>
public readonly record struct TargetZombie(long Id, Spot Position, int Health, int MaxHealth, float Speed, bool IsCrawler, bool CannotBeHit = false);

/// <summary>
/// Picks who a defense attacks, by the player's choice. Zombies that rank the same go nearest first, and zombies the
/// defense can never hit go last. Distances are along the ground, like the game's.
/// </summary>
public sealed class TargetPicker
{
    public const long Nobody = 0;

    /// <summary>A gun changes between two zombies that rank the same only for one this much closer, in meters, like the game's.</summary>
    private const double CloserBy = 1;

    private readonly List<Candidate> _inRange = new();

    /// <summary>
    /// The one zombie a gun aims at, or <see cref="Nobody"/> with none in range. A gun needs about a second to aim at a
    /// new zombie, so it stays on the one it has unless a better one comes along. Set to Weakest it stays on
    /// it until it is dead or out of range: health changes with every hit, and a gun that followed it would aim forever.
    /// </summary>
    public long Aim(IReadOnlyList<TargetZombie> zombies, Spot gun, double rangeSquared, TargetPriority priority, long current)
    {
        Collect(zombies, gun, rangeSquared, priority);

        if (_inRange.Count == 0) return Nobody;

        var best = _inRange[0];
        var held = default(Candidate?);

        for (var i = 0; i < _inRange.Count; i++)
        {
            var candidate = _inRange[i];

            if (candidate.CompareTo(best) < 0) best = candidate;

            if (candidate.Id == current) held = candidate;
        }

        return held is { } kept && Stays(kept, best, priority) ? kept.Id : best.Id;
    }

    /// <summary>
    /// Fills the list with the zombies a strike hits and returns true. False leaves the strike to the game: everyone in
    /// range is hit anyway, or there is no limit. The zombie a gun is aimed at always stays in.
    /// </summary>
    public bool TryPickHits(IReadOnlyList<TargetZombie> zombies, Spot defense, double rangeSquared, TargetPriority priority, int limit, long aimed, List<long> hits)
    {
        hits.Clear();

        if (limit <= 0) return false;

        Collect(zombies, defense, rangeSquared, priority);

        if (_inRange.Count <= limit) return false;

        _inRange.Sort();

        for (var i = 0; i < _inRange.Count; i++)
        {
            if (_inRange[i].Id == aimed) hits.Add(aimed);
        }

        for (var i = 0; i < _inRange.Count && hits.Count < limit; i++)
        {
            if (_inRange[i].Id != aimed) hits.Add(_inRange[i].Id);
        }

        return true;
    }

    private static bool Stays(Candidate kept, Candidate best, TargetPriority priority)
    {
        if (kept.CannotBeHit != best.CannotBeHit) return false;

        if (priority == TargetPriority.Weakest) return true;

        return kept.Rank == best.Rank && Math.Sqrt(kept.DistanceSquared) - Math.Sqrt(best.DistanceSquared) <= CloserBy;
    }

    private void Collect(IReadOnlyList<TargetZombie> zombies, Spot defense, double rangeSquared, TargetPriority priority)
    {
        _inRange.Clear();

        for (var i = 0; i < zombies.Count; i++)
        {
            var zombie = zombies[i];
            var dx = zombie.Position.X - defense.X;
            var dz = zombie.Position.Z - defense.Z;
            var distanceSquared = dx * dx + dz * dz;

            if (distanceSquared <= rangeSquared) _inRange.Add(new Candidate(zombie.Id, zombie.CannotBeHit, RankOf(zombie, priority), distanceSquared));
        }
    }

    /// <summary>Lower goes first.</summary>
    private static double RankOf(TargetZombie zombie, TargetPriority priority) => priority switch
    {
        TargetPriority.Crawlers => zombie.IsCrawler ? 0 : 1,
        TargetPriority.Biggest => -zombie.MaxHealth,
        TargetPriority.Weakest => zombie.Health,
        TargetPriority.Fastest => -zombie.Speed,
        _ => 0,
    };

    private readonly record struct Candidate(long Id, bool CannotBeHit, double Rank, double DistanceSquared) : IComparable<Candidate>
    {
        public int CompareTo(Candidate other)
        {
            if (CannotBeHit != other.CannotBeHit) return CannotBeHit ? 1 : -1;

            var byRank = Rank.CompareTo(other.Rank);

            if (byRank != 0) return byRank;

            var byDistance = DistanceSquared.CompareTo(other.DistanceSquared);

            return byDistance != 0 ? byDistance : Id.CompareTo(other.Id);
        }
    }
}
