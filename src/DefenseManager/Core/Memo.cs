using System;
using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// The last answer to one question and what it was worked out from. A game call whose answer depends only on a few
/// numbers is made again only when one of them changes.
/// </summary>
public sealed class Memo<TKey, TValue> where TKey : IEquatable<TKey>
{
    private bool _has;
    private TKey _key = default!;
    private TValue _value = default!;

    public bool TryGet(TKey key, out TValue value)
    {
        value = _value;

        return _has && EqualityComparer<TKey>.Default.Equals(_key, key);
    }

    /// <summary>Keeps the answer and hands it back.</summary>
    public TValue Keep(TKey key, TValue value)
    {
        _has = true;
        _key = key;
        _value = value;

        return value;
    }

    public void Forget()
    {
        _has = false;
        _key = default!;
        _value = default!;
    }
}
