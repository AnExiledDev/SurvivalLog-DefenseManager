using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// What was worked out for each of the game's defenses or zombies, kept by the game object's address or id from one
/// read to the next, so a read asks the game only about what is new. The caller checks that a kept part is still the
/// same one (the game reuses an object for a new one under a new id). A part not seen in a read is dropped at its end,
/// and a new load or a new set of tables drops them all.
/// </summary>
public sealed class AgentCache<TPart> where TPart : class
{
    private readonly Dictionary<long, Kept> _kept = new();
    private readonly List<long> _gone = new();
    private GameLoad _load;
    private long _tables;
    private int _read;
    private int _seen;

    private sealed class Kept
    {
        public Kept(TPart part, int seenAt)
        {
            Part = part;
            SeenAt = seenAt;
        }

        public TPart Part { get; set; }

        public int SeenAt { get; set; }
    }

    public int Count => _kept.Count;

    /// <summary>Drops every part kept.</summary>
    public void Clear() => _kept.Clear();

    /// <summary>Starts a read.</summary>
    public void Begin(GameLoad load, long tables)
    {
        if (load != _load || tables != _tables) _kept.Clear();

        _load = load;
        _tables = tables;
        _read++;
        _seen = 0;
    }

    /// <summary>The part kept for this key, or null. Either way the key counts as seen in this read.</summary>
    public TPart? Find(long key)
    {
        if (!_kept.TryGetValue(key, out var kept)) return null;

        See(kept);

        return kept.Part;
    }

    /// <summary>Keeps the part for this key in place of any it had, and hands it back.</summary>
    public TPart Keep(long key, TPart part)
    {
        if (_kept.TryGetValue(key, out var kept))
        {
            kept.Part = part;
            See(kept);

            return part;
        }

        _kept[key] = new Kept(part, _read);
        _seen++;

        return part;
    }

    /// <summary>Ends a read: the parts whose keys it did not see are dropped.</summary>
    public void End()
    {
        if (_seen == _kept.Count) return;

        foreach (var (key, kept) in _kept)
        {
            if (kept.SeenAt != _read) _gone.Add(key);
        }

        foreach (var key in _gone) _kept.Remove(key);

        _gone.Clear();
    }

    private void See(Kept kept)
    {
        if (kept.SeenAt == _read) return;

        kept.SeenAt = _read;
        _seen++;
    }
}
