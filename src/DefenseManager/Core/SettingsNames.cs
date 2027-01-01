// The two kinds of settings a defense has. They are kept, saved and inherited the same way.
global using PowerPolicy = DefenseManager.Core.SettingsPolicy<DefenseManager.Core.PowerMode>;
global using PowerSettings = DefenseManager.Core.DefenseSettings<DefenseManager.Core.PowerMode>;
global using TargetPolicy = DefenseManager.Core.SettingsPolicy<DefenseManager.Core.TargetPriority>;
global using TargetSettings = DefenseManager.Core.DefenseSettings<DefenseManager.Core.TargetPriority>;

namespace DefenseManager.Core;

/// <summary>The loaded save's power settings.</summary>
public sealed class PowerSlot : SettingsSlot<PowerMode>
{
    private static readonly SettingsFile<PowerMode> Format = new(
        "# Defense Manager power settings. One line per setting: save, defense or type, defense key or furniture id, mode.",
        PowerModes.Parse,
        PowerModes.ConfigName);

    public PowerSlot(ISettingsFile file)
        : base(file, Format)
    {
    }
}

/// <summary>The loaded save's target settings.</summary>
public sealed class TargetSlot : SettingsSlot<TargetPriority>
{
    private static readonly SettingsFile<TargetPriority> Format = new(
        "# Defense Manager target settings. One line per setting: save, defense or type, defense key or furniture id, target.",
        TargetPriorities.Parse,
        TargetPriorities.ConfigName);

    public TargetSlot(ISettingsFile file)
        : base(file, Format)
    {
    }
}
