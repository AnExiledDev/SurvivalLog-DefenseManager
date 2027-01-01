using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// One save's settings of one kind (power, or targets): the defenses with a setting
/// of their own, and the furniture types with one. A defense or type that is not listed has none and follows the level
/// above it.
/// </summary>
public sealed record DefenseSettings<TMode>(IReadOnlyDictionary<DefenseKey, TMode> Defenses, IReadOnlyDictionary<int, TMode> Types)
    where TMode : struct
{
    public static readonly DefenseSettings<TMode> None = new(new Dictionary<DefenseKey, TMode>(), new Dictionary<int, TMode>());

    public TMode? DefenseSetting(DefenseKey key) => Defenses.TryGetValue(key, out var mode) ? mode : null;

    /// <summary>
    /// The defense's own setting. An upgraded defense has none under its new type at first, so it has the one it had
    /// at a lower level on the same spot, the nearest level first.
    /// </summary>
    public TMode? DefenseSetting(DefenseKey key, UpgradeChain upgrades)
    {
        if (Defenses.TryGetValue(key, out var mode)) return mode;

        if (Defenses.Count == 0) return null;

        var below = upgrades.Below(key.ConfigId);

        for (var i = 0; i < below.Count; i++)
        {
            if (Defenses.TryGetValue(key with { ConfigId = below[i] }, out mode)) return mode;
        }

        return null;
    }

    public TMode? TypeSetting(int configId) => Types.TryGetValue(configId, out var mode) ? mode : null;

    /// <summary>The settings with this defense's own setting changed; null takes it away.</summary>
    public DefenseSettings<TMode> WithDefense(DefenseKey key, TMode? mode) => this with { Defenses = Changed(Defenses, key, mode) };

    /// <summary>
    /// The same, for a setting picked on the panel: what the other levels of the defense's line had on that spot goes,
    /// since the setting picked now is the one the defense has, whatever level it was before or is upgraded to later.
    /// </summary>
    public DefenseSettings<TMode> WithDefense(DefenseKey key, TMode? mode, UpgradeChain upgrades)
    {
        var changed = Changed(Defenses, key, mode);
        var others = upgrades.Others(key.ConfigId);

        for (var i = 0; i < others.Count; i++) changed.Remove(key with { ConfigId = others[i] });

        return this with { Defenses = changed };
    }

    /// <summary>The settings with this type's setting changed; null takes it away.</summary>
    public DefenseSettings<TMode> WithType(int configId, TMode? mode) => this with { Types = Changed(Types, configId, mode) };

    private static Dictionary<TKey, TMode> Changed<TKey>(IReadOnlyDictionary<TKey, TMode> settings, TKey key, TMode? mode)
        where TKey : notnull
    {
        var changed = new Dictionary<TKey, TMode>();

        foreach (var (settingKey, setting) in settings) changed[settingKey] = setting;

        if (mode is { } set) changed[key] = set;
        else changed.Remove(key);

        return changed;
    }
}

/// <summary>
/// What a defense is set to. Its own setting wins; without one it follows its furniture type's setting; a type
/// without one follows the global default from the config.
/// </summary>
public sealed record SettingsPolicy<TMode>(DefenseSettings<TMode> Settings, TMode Global)
    where TMode : struct
{
    /// <summary>The game's defense upgrades, so an upgraded defense keeps the setting it had before.</summary>
    public UpgradeChain Upgrades { get; init; } = UpgradeChain.None;

    public TMode ModeOf(DefenseKey key) => OwnSetting(key) ?? TypeMode(key.ConfigId);

    /// <summary>The defense's own setting, one it kept through an upgrade included; null when it follows its type.</summary>
    public TMode? OwnSetting(DefenseKey key) => Settings.DefenseSetting(key, Upgrades);

    public TMode TypeMode(int configId) => Settings.TypeSetting(configId) ?? Global;

    /// <summary>True when every setting is this one, the global default included.</summary>
    public bool IsAll(TMode mode) => IsSame(Global, mode) && AreAll(Settings.Types.Values, mode) && AreAll(Settings.Defenses.Values, mode);

    private static bool AreAll(IEnumerable<TMode> modes, TMode mode)
    {
        foreach (var other in modes)
        {
            if (!IsSame(other, mode)) return false;
        }

        return true;
    }

    private static bool IsSame(TMode one, TMode other) => EqualityComparer<TMode>.Default.Equals(one, other);
}
