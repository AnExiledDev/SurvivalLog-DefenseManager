using System.Text.Json;
using DefenseManager.Core;
using Xunit;
using static DefenseManager.Tests.FakeGame;

namespace DefenseManager.Tests;

public class TargetSettingsTests
{
    private const int GunType = 36012;
    private const int BetterGun = 36013;

    private static readonly UpgradeChain Upgrades = UpgradeChain.From(new[] { (GunType, BetterGun) });

    private static Defense Turret(long id, double x, int type = GunType) => Def(id, x: x, name: "Nail Gun") with { ConfigId = type };

    private static Survey Yard(params Defense[] defenses) =>
        Assert.IsType<DefenseRead.Ready>(Game(defenses).Read()).Survey;

    private static FakeGame Game(params Defense[] defenses)
    {
        var game = new FakeGame
        {
            Kinds =
            {
                [GunType] = new DefenseKind(GunType, 1, Array.Empty<Stat>(), PicksTargets: true),
                [BetterGun] = new DefenseKind(BetterGun, 2, Array.Empty<Stat>(), PicksTargets: true),
                [36001] = new DefenseKind(36001, 1, Array.Empty<Stat>()),
            },
        };

        foreach (var defense in defenses) game.Defenses.Add(defense);

        return game;
    }

    private static TargetSlot Slot(FakePowerFile file, string? save = "Save_01")
    {
        var slot = new TargetSlot(file);

        slot.Follow(save);
        slot.Load();

        return slot;
    }

    private static string Press(SettingScope scope, long id, TargetPriority? priority, TargetSlot slot, Survey? survey) =>
        TargetPress.Set(scope, id, priority, survey, slot, TargetPriority.Biggest, Upgrades);

    private static TargetPriority PriorityOf(Defense defense, TargetSlot slot) =>
        new TargetPolicy(slot.Settings, TargetPriority.Biggest) { Upgrades = Upgrades }.ModeOf(DefenseKey.Of(defense.ConfigId, defense.Position));

    [Fact]
    public void A_defenses_own_target_beats_its_types_and_its_types_beats_the_default()
    {
        var (first, second) = (Turret(1, x: 1), Turret(2, x: 9));
        var survey = Yard(first, second);
        var slot = Slot(new FakePowerFile());

        Assert.Equal(TargetPriority.Biggest, PriorityOf(first, slot));

        Assert.Equal("Every Nail Gun set to Nearest first.", Press(SettingScope.Type, 1, TargetPriority.Nearest, slot, survey));
        Assert.Equal("Nail Gun set to Crawlers first.", Press(SettingScope.Defense, 1, TargetPriority.Crawlers, slot, survey));

        Assert.Equal(TargetPriority.Crawlers, PriorityOf(first, slot));
        Assert.Equal(TargetPriority.Nearest, PriorityOf(second, slot));

        Press(SettingScope.Defense, 1, null, slot, survey);
        Assert.Equal(TargetPriority.Nearest, PriorityOf(first, slot));

        Press(SettingScope.Type, 1, null, slot, survey);
        Assert.Equal(TargetPriority.Biggest, PriorityOf(first, slot));
    }

    [Fact]
    public void Targets_come_back_with_their_save_and_stay_through_an_upgrade()
    {
        var file = new FakePowerFile();
        var gun = Turret(1, x: 1);

        Press(SettingScope.Defense, 1, TargetPriority.Fastest, Slot(file), Yard(gun));

        Assert.Equal(TargetPriority.Fastest, PriorityOf(gun with { ConfigId = BetterGun }, Slot(file)));
        Assert.Equal(TargetPriority.Biggest, PriorityOf(gun, Slot(file, "Save_02")));
    }

    [Fact]
    public void A_target_press_that_cannot_work_says_why_and_saves_nothing()
    {
        var file = new FakePowerFile();
        var survey = Yard(Turret(1, x: 1), Def(2, x: 3));

        Assert.Equal("You can't choose targets for that defense.", Press(SettingScope.Defense, 2, TargetPriority.Nearest, Slot(file), survey));
        Assert.Equal("You can't choose targets for that defense.", Press(SettingScope.Defense, 77, TargetPriority.Nearest, Slot(file), survey));
        Assert.Equal(Texts.NoGame.Pick(isChinese: false), Press(SettingScope.Defense, 1, TargetPriority.Nearest, Slot(file), null));
        Assert.Equal(Texts.NoSave.Pick(isChinese: false), Press(SettingScope.Defense, 1, TargetPriority.Nearest, Slot(file, save: null), survey));
        Assert.Equal("", file.Text);

        file.IsUnreadable = true;
        Assert.Equal(Texts.Unreadable.Pick(isChinese: false), Press(SettingScope.Defense, 1, TargetPriority.Nearest, Slot(file), survey));
    }

    [Fact]
    public void Every_target_has_a_config_name_that_reads_back_and_the_default_comes_first()
    {
        Assert.Equal(new[] { "Default", "Nearest", "Crawlers", "Biggest", "Weakest", "Fastest" }, TargetPriorities.ConfigNames);

        foreach (var priority in Enum.GetValues<TargetPriority>()) Assert.Equal(priority, TargetPriorities.Parse(TargetPriorities.ConfigName(priority)));

        Assert.Equal(TargetPriority.Crawlers, TargetPriorities.Parse(" crawlers "));
        Assert.Null(TargetPriorities.Parse("Loudest"));
        Assert.Null(TargetPriorities.Parse("2"));
    }

    [Theory]
    [InlineData(10, 8f, 2, 1, ModAttack.None, true)]
    [InlineData(10, 8f, 0, 4, ModAttack.None, true)]
    [InlineData(10, 8f, 0, 0, ModAttack.None, false)]
    [InlineData(0, 8f, 0, 4, ModAttack.None, false)]
    [InlineData(10, 0f, 0, 4, ModAttack.None, false)]
    [InlineData(10, 8f, 2, 1, ModAttack.Aimed, true)]
    [InlineData(10, 8f, 0, 4, ModAttack.Aimed, false)]
    [InlineData(10, 8f, 2, 1, ModAttack.PicksItsOwn, false)]
    public void Only_a_defense_that_has_to_choose_who_to_attack_offers_targets(int attack, float range, int mode, int limit, ModAttack modAttack, bool expected)
    {
        var row = new TowerRow { Attack = attack, AttackRange = range, TargetMode = mode, MaxHitTargets = limit, ModAttack = modAttack };

        Assert.Equal(expected, row.PicksTargets);
    }

    [Fact]
    public void The_view_gives_target_choices_only_to_the_defenses_that_have_them()
    {
        var gun = Turret(1, x: 1);
        var slot = Slot(new FakePowerFile());
        var survey = Yard(gun, Def(2, x: 3));

        Press(SettingScope.Defense, 1, TargetPriority.Crawlers, slot, survey);

        var view = JsonDocument.Parse(DefenseView.Build(survey, targets: new TargetPolicy(slot.Settings, TargetPriority.Biggest))).RootElement;
        var rows = view.GetProperty("defenses").EnumerateArray().ToDictionary(row => row.GetProperty("id").ToString(), row => row.GetProperty("target"));

        Assert.Equal("Biggest first", view.GetProperty("globalTarget").GetProperty("label").GetString());
        Assert.Equal("Crawlers", rows["1"].GetProperty("own").GetString());
        Assert.Equal(JsonValueKind.Null, rows["1"].GetProperty("typeOwn").ValueKind);
        Assert.Equal("Biggest", rows["1"].GetProperty("typeMode").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, rows["2"].ValueKind);
    }

    [Fact]
    public void The_panel_sets_targets_for_one_defense_for_its_type_and_as_the_default()
    {
        var page = new PageScript();
        var settings = new PanelSettings("F7", false, PowerMode.WaveOnly, 15, 1f, 1f, 1f, DefaultTarget: TargetPriority.Biggest);

        page.Open(DefenseView.Of(Game(Turret(1, x: 1), Def(2, x: 3)).Read(), settings: settings, targets: new TargetPolicy(TargetSettings.None, TargetPriority.Biggest))!);
        page.Click("panelButtonWith('tab', 'targets')");

        Assert.Equal("Global (Biggest first)", page.Text("panelButtonWith('targettype', '1|none').textContent"));
        Assert.Equal("1", page.Text("document.querySelectorAll('.dm-ptype').length"));

        page.Click("panelButtonWith('targettype', '1|Crawlers')");
        page.Status("ok");
        page.Click("panelButtonWith('tab', 'list')");
        page.Click("panelButtonWith('pick', '1')");

        Assert.Equal("Same as every Nail Gun (Biggest first)", page.Text("panelButtonWith('target', '1|none').textContent"));

        page.Click("panelButtonWith('target', '1|Weakest')");
        page.Status("ok");
        page.Click("panelButtonWith('tab', 'settings')");

        Assert.True(page.Is("panelButtonWith('set', 'defaulttarget|Biggest').classList.contains('on')"));

        page.Click("panelButtonWith('set', 'defaulttarget|Default')");

        Assert.Equal(
            new PageCommand[]
            {
                new PageCommand.TargetType(1, TargetPriority.Crawlers),
                new PageCommand.Target(1, TargetPriority.Weakest),
                new PageCommand.Setting(new SettingChange.DefaultTarget(TargetPriority.GameDefault)),
            },
            page.Sent);
    }

    [Theory]
    [InlineData("slmod|defensemanager|target|1")]
    [InlineData("slmod|defensemanager|target|x|Nearest")]
    [InlineData("slmod|defensemanager|target|1|AlwaysOn")]
    [InlineData("slmod|defensemanager|targettype|1|Nearest|2")]
    public void A_target_message_that_makes_no_sense_changes_nothing(string message)
    {
        Assert.IsType<PageCommand.Unknown>(PageCommand.Parse(message));
    }

    [Fact]
    public void Picking_none_lets_go_of_the_target()
    {
        Assert.Equal(new PageCommand.Target(-7, null), PageCommand.Parse("slmod|defensemanager|target|-7|none"));
        Assert.Equal(new PageCommand.TargetType(7, null), PageCommand.Parse("slmod|defensemanager|targettype|7|none"));
        Assert.Null(SettingChange.Parse("defaulttarget", "none"));
    }
}
