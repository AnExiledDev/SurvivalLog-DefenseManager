using DefenseManager.Core;
using Xunit;
using static DefenseManager.Tests.FakePowerGame;

namespace DefenseManager.Tests;

public class PowerPressTests
{
    private const PowerMode Global = PowerMode.WaveOnly;

    private static FakePowerGame Home() => new()
    {
        Defenses =
        {
            Unit(1, x: 10, z: 4),
            Unit(2, x: -20, z: 4),
            Unit(3, configId: Lamp, x: 12, z: 4, name: "Flood lamp"),
            Unit(4, configId: Barricade, x: 0, isElectrical: false, name: "Barricade"),
        },
    };

    private static PowerSlot Slot(FakePowerFile file)
    {
        var slot = new PowerSlot(file);

        slot.Follow("Save_01");
        slot.Load();

        return slot;
    }

    private static string Press(SettingScope target, long id, FakePowerGame game, PowerSlot slot, PowerMode? mode = PowerMode.AlwaysOn) =>
        PowerPress.Set(target, id, mode, game.ReadPower(), slot, Global, UpgradeChain.None);

    private static PowerUnit UnitOf(FakePowerGame game, long id) => game.Defenses.Single(defense => defense.Id == id);

    [Fact]
    public void Picking_a_mode_for_a_defense_sets_it_and_picking_none_puts_it_back_on_its_type_setting()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());
        var key = UnitOf(game, 1).Key;

        Press(SettingScope.Type, 1, game, slot, PowerMode.Proximity);
        Press(SettingScope.Defense, 1, game, slot, PowerMode.GameDefault);

        Assert.Equal(PowerMode.GameDefault, slot.Settings.DefenseSetting(key));

        Press(SettingScope.Defense, 1, game, slot, null);

        Assert.Null(slot.Settings.DefenseSetting(key));
        Assert.Equal(PowerMode.Proximity, new PowerPolicy(slot.Settings, Global).ModeOf(key));
    }

    [Fact]
    public void The_defense_button_changes_only_that_defense()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());

        Press(SettingScope.Defense, 1, game, slot);

        var policy = new PowerPolicy(slot.Settings, Global);

        Assert.Equal(PowerMode.AlwaysOn, policy.ModeOf(UnitOf(game, 1).Key));
        Assert.Equal(Global, policy.ModeOf(UnitOf(game, 2).Key));
    }

    [Fact]
    public void Picking_a_mode_for_a_type_sets_it_and_picking_none_puts_the_type_back_on_the_global_setting()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());

        Press(SettingScope.Type, 1, game, slot, PowerMode.Proximity);

        Assert.Equal(PowerMode.Proximity, slot.Settings.TypeSetting(Coil));

        Press(SettingScope.Type, 1, game, slot, null);

        Assert.Null(slot.Settings.TypeSetting(Coil));
        Assert.Equal(Global, new PowerPolicy(slot.Settings, Global).ModeOf(UnitOf(game, 2).Key));
    }

    [Fact]
    public void The_type_button_reaches_every_defense_of_that_type_and_no_other()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());

        Press(SettingScope.Type, 1, game, slot);

        var policy = new PowerPolicy(slot.Settings, Global);

        Assert.Equal(PowerMode.AlwaysOn, policy.ModeOf(UnitOf(game, 1).Key));
        Assert.Equal(PowerMode.AlwaysOn, policy.ModeOf(UnitOf(game, 2).Key));
        Assert.Equal(Global, policy.ModeOf(UnitOf(game, 3).Key));
    }

    /// <summary>
    /// The page sends an instance id; the setting is filed under the type and spot of the defense standing there at the
    /// press, so a defense built again in the same spot (with a new id) keeps it.
    /// </summary>
    [Fact]
    public void A_setting_lands_on_the_spot_of_the_defense_pressed_and_holds_for_one_rebuilt_there()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());

        Press(SettingScope.Defense, 2, game, slot);

        var rebuilt = Unit(9, x: -20, z: 4);

        Assert.Equal(PowerMode.AlwaysOn, new PowerPolicy(slot.Settings, Global).ModeOf(rebuilt.Key));
    }

    /// <summary>
    /// The game upgrades a defense by building the next level, with a new id, on the spot of the old one. Following the
    /// type there must clear the setting the defense kept from before, or it would still run in that mode.
    /// </summary>
    [Fact]
    public void Following_the_type_on_an_upgraded_defense_clears_the_setting_it_kept_from_before()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());
        var upgrades = UpgradeChain.From(new[] { (Coil, BigCoil) });

        PowerPress.Set(SettingScope.Defense, 1, PowerMode.AlwaysOn, game.ReadPower(), slot, Global, upgrades);
        game.Defenses[0] = Unit(7, configId: BigCoil, x: 10, z: 4, name: "Big tesla coil");

        Assert.Equal(PowerMode.AlwaysOn, new PowerPolicy(slot.Settings, Global) { Upgrades = upgrades }.ModeOf(UnitOf(game, 7).Key));

        var message = PowerPress.Set(SettingScope.Defense, 7, null, game.ReadPower(), slot, Global, upgrades);

        Assert.Equal("Big tesla coil now follows its type setting (Wave only).", message);
        Assert.Empty(slot.Settings.Defenses);
    }

    [Fact]
    public void Each_press_says_what_the_setting_is_now()
    {
        var game = Home();
        var slot = Slot(new FakePowerFile());

        Assert.Equal("Tesla coil set to Always on.", Press(SettingScope.Defense, 1, game, slot));
        Assert.Equal("Every Tesla coil set to Always on.", Press(SettingScope.Type, 1, game, slot));

        Assert.Equal("Tesla coil now follows its type setting (Always on).", Press(SettingScope.Defense, 1, game, slot, null));
        Assert.Equal("Every Tesla coil now follows the global setting (Wave only).", Press(SettingScope.Type, 1, game, slot, null));
    }

    [Fact]
    public void A_defense_with_no_power_switch_or_one_that_is_gone_changes_nothing()
    {
        var game = Home();
        var file = new FakePowerFile();
        var slot = Slot(file);

        Assert.Equal(Texts.NoSwitch.En, Press(SettingScope.Defense, 4, game, slot));
        Assert.Equal(Texts.NoSwitch.En, Press(SettingScope.Type, 4, game, slot));
        Assert.Equal(Texts.NoSwitch.En, Press(SettingScope.Defense, 99, game, slot));
        Assert.Empty(slot.Settings.Defenses);
        Assert.Empty(slot.Settings.Types);
        Assert.Equal("", file.Text);
    }

    [Fact]
    public void With_no_game_loaded_a_press_asks_for_one()
    {
        var game = Home();
        game.IsNoGame = true;

        Assert.Equal(Texts.NoGame.En, Press(SettingScope.Defense, 1, game, Slot(new FakePowerFile())));
    }

    [Fact]
    public void A_game_with_no_save_yet_is_asked_to_save_first()
    {
        Assert.Equal(Texts.NoSave.En, PowerPress.Set(SettingScope.Defense, 1, PowerMode.AlwaysOn, Home().ReadPower(), new PowerSlot(new FakePowerFile()), Global, UpgradeChain.None));
    }

    [Fact]
    public void A_settings_file_that_cannot_be_read_is_reported_and_nothing_changes()
    {
        var file = new FakePowerFile { IsUnreadable = true };
        var slot = Slot(file);

        Assert.Equal(Texts.Unreadable.En, Press(SettingScope.Type, 1, Home(), slot));
        Assert.Empty(slot.Settings.Types);
    }

    [Fact]
    public void A_setting_that_could_not_be_written_says_it_lasts_only_until_the_game_closes()
    {
        var slot = Slot(new FakePowerFile { FailsToWrite = true });

        var message = Press(SettingScope.Defense, 1, Home(), slot);

        Assert.StartsWith("Tesla coil set to Always on.", message);
        Assert.EndsWith("so it only lasts until you close the game.", message);
    }
}
