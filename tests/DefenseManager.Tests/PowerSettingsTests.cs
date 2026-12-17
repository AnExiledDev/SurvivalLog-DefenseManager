using DefenseManager.Core;
using Xunit;

namespace DefenseManager.Tests;

public class PowerSettingsTests
{
    private const int Coil = FakePowerGame.Coil;
    private const int Lamp = FakePowerGame.Lamp;

    private static readonly DefenseKey CoilAtGate = DefenseKey.Of(Coil, new Spot(10, 0, 4));
    private static readonly DefenseKey CoilAtWall = DefenseKey.Of(Coil, new Spot(-20, 0, 4));
    private static readonly DefenseKey LampAtGate = DefenseKey.Of(Lamp, new Spot(12, 0, 4));

    // ===== Which mode a defense runs in =====

    [Fact]
    public void A_defenses_own_setting_beats_its_type_and_its_type_beats_the_global_default()
    {
        var settings = PowerSettings.None.WithType(Coil, PowerMode.Proximity).WithDefense(CoilAtGate, PowerMode.AlwaysOn);
        var policy = new PowerPolicy(settings, PowerMode.WaveOnly);

        Assert.Equal(PowerMode.AlwaysOn, policy.ModeOf(CoilAtGate));
        Assert.Equal(PowerMode.Proximity, policy.ModeOf(CoilAtWall));
        Assert.Equal(PowerMode.WaveOnly, policy.ModeOf(LampAtGate));
    }

    [Fact]
    public void Clearing_a_defenses_own_setting_puts_it_back_on_its_type_setting()
    {
        var settings = PowerSettings.None.WithType(Coil, PowerMode.Proximity).WithDefense(CoilAtGate, PowerMode.AlwaysOn).WithDefense(CoilAtGate, null);

        Assert.Equal(PowerMode.Proximity, new PowerPolicy(settings, PowerMode.WaveOnly).ModeOf(CoilAtGate));
        Assert.Empty(settings.Defenses);
    }

    [Fact]
    public void Clearing_a_type_setting_puts_its_defenses_back_on_the_global_default()
    {
        var settings = PowerSettings.None.WithType(Coil, PowerMode.Proximity).WithType(Coil, null);

        Assert.Equal(PowerMode.WaveOnly, new PowerPolicy(settings, PowerMode.WaveOnly).ModeOf(CoilAtWall));
        Assert.Empty(settings.Types);
    }

    [Fact]
    public void A_defense_with_its_own_setting_keeps_it_when_its_type_setting_changes()
    {
        var settings = PowerSettings.None.WithDefense(CoilAtGate, PowerMode.GameDefault).WithType(Coil, PowerMode.AlwaysOn);

        Assert.Equal(PowerMode.GameDefault, new PowerPolicy(settings, PowerMode.WaveOnly).ModeOf(CoilAtGate));
    }

    // ===== Upgrading a defense where it stands =====

    // The game's Electric Trap line from Config_TowerDevice.UpgradeToId: an Electric Trap upgrades to a Reinforced
    // Electric Trap and that to a High-Voltage Fence. The Mechanical Chainsaw is in a line of its own.
    private const int Trap = 36003;
    private const int ReinforcedTrap = 36008;
    private const int Fence = 36009;
    private const int Chainsaw = 36004;
    private const int FastChainsaw = 36010;

    private static readonly UpgradeChain Upgrades = UpgradeChain.From(new[] { (Trap, ReinforcedTrap), (ReinforcedTrap, Fence), (Chainsaw, FastChainsaw), (Fence, 0) });

    private static readonly Spot Gate = new(10, 0, 4);

    private static PowerPolicy UpgradePolicy(PowerSettings settings) => new(settings, PowerMode.WaveOnly) { Upgrades = Upgrades };

    /// <summary>
    /// The game upgrades a defense by taking it down and building the next level on the same spot (AE_UpgradeTowerDevice),
    /// so the new one has another type and the setting was filed under the old one.
    /// </summary>
    [Fact]
    public void An_upgraded_defense_keeps_the_setting_it_had_before_the_upgrade()
    {
        var policy = UpgradePolicy(PowerSettings.None.WithType(ReinforcedTrap, PowerMode.Proximity).WithDefense(DefenseKey.Of(Trap, Gate), PowerMode.AlwaysOn));

        Assert.Equal(PowerMode.AlwaysOn, policy.ModeOf(DefenseKey.Of(ReinforcedTrap, Gate)));
        Assert.Equal(PowerMode.AlwaysOn, policy.OwnSetting(DefenseKey.Of(ReinforcedTrap, Gate)));
        Assert.Equal(PowerMode.AlwaysOn, policy.ModeOf(DefenseKey.Of(Fence, Gate)));
    }

    [Fact]
    public void Only_an_upgrade_on_the_same_spot_takes_a_setting_and_never_one_from_a_higher_level()
    {
        var policy = UpgradePolicy(PowerSettings.None.WithDefense(DefenseKey.Of(Trap, Gate), PowerMode.AlwaysOn).WithDefense(DefenseKey.Of(Fence, new Spot(-20, 0, 4)), PowerMode.GameDefault));

        Assert.Equal(PowerMode.WaveOnly, policy.ModeOf(DefenseKey.Of(ReinforcedTrap, new Spot(-20, 0, 4))));
        Assert.Equal(PowerMode.WaveOnly, policy.ModeOf(DefenseKey.Of(FastChainsaw, Gate)));
        Assert.Equal(PowerMode.WaveOnly, policy.ModeOf(DefenseKey.Of(Trap, new Spot(-20, 0, 4))));
    }

    /// <summary>A defense's own setting is the one it has now, so a later level never brings back the one picked before it.</summary>
    [Fact]
    public void A_setting_picked_after_an_upgrade_takes_the_place_of_the_one_from_before()
    {
        var before = PowerSettings.None.WithDefense(DefenseKey.Of(Trap, Gate), PowerMode.AlwaysOn);

        var picked = before.WithDefense(DefenseKey.Of(ReinforcedTrap, Gate), PowerMode.Proximity, Upgrades);

        Assert.Equal(new[] { DefenseKey.Of(ReinforcedTrap, Gate) }, picked.Defenses.Keys);
        Assert.Equal(PowerMode.Proximity, UpgradePolicy(picked).ModeOf(DefenseKey.Of(Fence, Gate)));
        Assert.Empty(picked.WithDefense(DefenseKey.Of(ReinforcedTrap, Gate), null, Upgrades).Defenses);
    }

    /// <summary>
    /// A defense taken down and built again at a lower level on the same spot is a new one; picking its setting clears
    /// what a higher level there had, so upgrading it again does not bring that back.
    /// </summary>
    [Fact]
    public void A_setting_picked_for_a_lower_level_clears_what_a_higher_one_on_that_spot_had()
    {
        var before = PowerSettings.None.WithDefense(DefenseKey.Of(Fence, Gate), PowerMode.GameDefault);

        var picked = before.WithDefense(DefenseKey.Of(Trap, Gate), PowerMode.AlwaysOn, Upgrades);

        Assert.Equal(PowerMode.AlwaysOn, UpgradePolicy(picked).ModeOf(DefenseKey.Of(Fence, Gate)));
    }

    [Fact]
    public void A_setting_picked_for_one_defense_leaves_other_spots_and_other_lines_alone()
    {
        var before = PowerSettings.None.WithDefense(DefenseKey.Of(Trap, new Spot(-20, 0, 4)), PowerMode.AlwaysOn).WithDefense(DefenseKey.Of(Chainsaw, Gate), PowerMode.GameDefault);

        var picked = before.WithDefense(DefenseKey.Of(ReinforcedTrap, Gate), null, Upgrades);

        Assert.Equal(2, picked.Defenses.Count);
    }

    [Fact]
    public void The_levels_below_a_type_come_nearest_first_and_a_level_two_lines_lead_to_has_both()
    {
        // The game's Spiked Barricade (36007) is the top level of both the Sandbags and the Spike Barrier lines.
        var chain = UpgradeChain.From(new[] { (36001, 36005), (36005, 36007), (36002, 36006), (36006, 36007) });

        Assert.Equal(new[] { 36005, 36006, 36001, 36002 }, chain.Below(36007));
        Assert.Equal(new[] { 36001 }, chain.Below(36005));
        Assert.Empty(chain.Below(36001));
        Assert.Empty(chain.Below(Trap));
    }

    /// <summary>A table that loops must not hang the pass or list a type below itself.</summary>
    [Fact]
    public void An_upgrade_loop_in_the_table_ends()
    {
        var chain = UpgradeChain.From(new[] { (1, 2), (2, 3), (3, 1), (4, 4) });

        Assert.Equal(new[] { 2, 3 }, chain.Below(1).OrderBy(id => id));
        Assert.Empty(chain.Below(4));
    }

    // ===== Names in the config and the file =====

    [Theory]
    [InlineData("WaveOnly", PowerMode.WaveOnly)]
    [InlineData("AlwaysOn", PowerMode.AlwaysOn)]
    [InlineData("Proximity", PowerMode.Proximity)]
    [InlineData("Default", PowerMode.GameDefault)]
    [InlineData(" alwayson ", PowerMode.AlwaysOn)]
    [InlineData("DEFAULT", PowerMode.GameDefault)]
    public void A_config_name_reads_as_its_mode_case_aside(string name, PowerMode mode)
    {
        Assert.Equal(mode, PowerModes.Parse(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Off")]
    [InlineData("Wave only")]
    public void Anything_else_is_no_mode(string? name)
    {
        Assert.Null(PowerModes.Parse(name));
    }

    /// <summary>BepInEx puts a config value it does not accept back to the first one listed, so that must be the default.</summary>
    [Fact]
    public void The_config_lists_every_mode_by_a_name_it_reads_back_with_wave_only_first()
    {
        Assert.Equal("WaveOnly", PowerModes.ConfigNames[0]);
        Assert.Equal(Enum.GetValues<PowerMode>().OrderBy(mode => mode), PowerModes.ConfigNames.Select(name => PowerModes.Parse(name) ?? throw new InvalidOperationException(name)).OrderBy(mode => mode));
    }

    // ===== Which defense a setting belongs to =====

    [Fact]
    public void A_defense_is_known_by_its_type_and_where_it_stands_to_a_tenth_of_a_metre()
    {
        Assert.Equal(DefenseKey.Of(Coil, new Spot(1.04, 0, 2)), DefenseKey.Of(Coil, new Spot(0.96, 0, 2)));
        Assert.NotEqual(DefenseKey.Of(Coil, new Spot(1.0, 0, 2)), DefenseKey.Of(Coil, new Spot(1.1, 0, 2)));
        Assert.NotEqual(DefenseKey.Of(Coil, new Spot(1.0, 0, 2)), DefenseKey.Of(Lamp, new Spot(1.0, 0, 2)));
    }

    [Fact]
    public void A_defense_key_reads_back_from_its_text()
    {
        var key = DefenseKey.Of(Coil, new Spot(-12.25, 0.5, 1e6));

        Assert.True(DefenseKey.TryParse(key.ToString(), out var read));
        Assert.Equal(key, read);
    }

    [Theory]
    [InlineData("")]
    [InlineData("36101:1:2")]
    [InlineData("36101:1:2:3:4")]
    [InlineData("coil:1:2:3")]
    [InlineData("36101:1.5:2:3")]
    public void Text_that_is_not_a_defense_key_does_not_read_as_one(string text)
    {
        Assert.False(DefenseKey.TryParse(text, out _));
    }
}
