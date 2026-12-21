using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>
/// One save's power settings: the defenses with a setting of their own, and the furniture types with one. A defense
/// or type that is not listed has none and follows the level above it.
/// </summary>
public sealed record PowerSettings(IReadOnlyDictionary<DefenseKey, PowerMode> Defenses, IReadOnlyDictionary<int, PowerMode> Types)
{
    public static readonly PowerSettings None = new(new Dictionary<DefenseKey, PowerMode>(), new Dictionary<int, PowerMode>());

    public PowerMode? DefenseSetting(DefenseKey key) => Defenses.TryGetValue(key, out var mode) ? mode : null;

    /// <summary>
    /// The defense's own setting. An upgraded defense has none under its new type at first, so it has the one it had
    /// at a lower level on the same spot, the nearest level first.
    /// </summary>
    public PowerMode? DefenseSetting(DefenseKey key, UpgradeChain upgrades)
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

    public PowerMode? TypeSetting(int configId) => Types.TryGetValue(configId, out var mode) ? mode : null;

    /// <summary>The settings with this defense's own setting changed; null takes it away.</summary>
    public PowerSettings WithDefense(DefenseKey key, PowerMode? mode) => this with { Defenses = Changed(Defenses, key, mode) };

    /// <summary>
    /// The same, for a setting picked on the panel: what the other levels of the defense's line had on that spot goes,
    /// since the setting picked now is the one the defense has, whatever level it was before or is upgraded to later.
    /// </summary>
    public PowerSettings WithDefense(DefenseKey key, PowerMode? mode, UpgradeChain upgrades)
    {
        var changed = Changed(Defenses, key, mode);
        var others = upgrades.Others(key.ConfigId);

        for (var i = 0; i < others.Count; i++) changed.Remove(key with { ConfigId = others[i] });

        return this with { Defenses = changed };
    }

    /// <summary>The settings with this type's setting changed; null takes it away.</summary>
    public PowerSettings WithType(int configId, PowerMode? mode) => this with { Types = Changed(Types, configId, mode) };

    private static Dictionary<TKey, PowerMode> Changed<TKey>(IReadOnlyDictionary<TKey, PowerMode> settings, TKey key, PowerMode? mode)
        where TKey : notnull
    {
        var changed = new Dictionary<TKey, PowerMode>();

        foreach (var (settingKey, setting) in settings) changed[settingKey] = setting;

        if (mode is { } set) changed[key] = set;
        else changed.Remove(key);

        return changed;
    }
}

/// <summary>
/// Which mode a defense runs in. Its own setting wins; without one it follows its furniture type's setting; a type
/// without one follows the global default from the config.
/// </summary>
public sealed record PowerPolicy(PowerSettings Settings, PowerMode Global)
{
    /// <summary>The game's defense upgrades, so an upgraded defense keeps the setting it had before.</summary>
    public UpgradeChain Upgrades { get; init; } = UpgradeChain.None;

    public PowerMode ModeOf(DefenseKey key) => OwnSetting(key) ?? TypeMode(key.ConfigId);

    /// <summary>The defense's own setting, one it kept through an upgrade included; null when it follows its type.</summary>
    public PowerMode? OwnSetting(DefenseKey key) => Settings.DefenseSetting(key, Upgrades);

    public PowerMode TypeMode(int configId) => Settings.TypeSetting(configId) ?? Global;

    /// <summary>True when every setting is Default, so no defense is switched by the mod.</summary>
    public bool LeavesAllToGame() => Global == PowerMode.GameDefault && IsAllDefault(Settings.Types.Values) && IsAllDefault(Settings.Defenses.Values);

    private static bool IsAllDefault(IEnumerable<PowerMode> modes)
    {
        foreach (var mode in modes)
        {
            if (mode != PowerMode.GameDefault) return false;
        }

        return true;
    }
}
