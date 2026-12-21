using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// The character's jobs as action and target pairs, filled once per read. A job counts for a defense when its target
/// is the defense, and for one kind of job only when the action matches too, as the game's checks do.
/// </summary>
internal sealed class JobSet
{
    private readonly HashSet<long> _targets = new();
    private readonly HashSet<(int Action, long Target)> _jobs = new();

    public void Clear()
    {
        _targets.Clear();
        _jobs.Clear();
    }

    public void Add(int action, long target)
    {
        _targets.Add(target);
        _jobs.Add((action, target));
    }

    /// <summary>Whether any job is aimed at this target.</summary>
    public bool HasTarget(long target) => _targets.Contains(target);

    /// <summary>Whether this action is lined up for this target.</summary>
    public bool Has(int action, long target) => _jobs.Contains((action, target));
}
