using DefenseManager.Core;
using Xunit;
using static DefenseManager.Tests.FakeGame;

namespace DefenseManager.Tests;

/// <summary>The bar page.js puts on the game's Layout screen, fed the real core's view the way the plugin feeds it.</summary>
public class PageScriptTests
{
    private static FakeGame Home() => new() { Defenses = { Def(1), Def(2, cur: 0, broken: true), Def(3, cur: 100) } };

    private static string BarView(FakeGame game) => LayoutBar.View(isEnabled: true, isInLayout: true, Where.Home, game.Read) ?? throw new InvalidOperationException("no bar view");

    private static string PanelView(FakeGame game) => DefenseView.Of(game.Read()) ?? throw new InvalidOperationException("no panel view");

    /// <summary>A loaded game with the panel on F7, its Layout screen open and the bar's view sent.</summary>
    private static PageScript InLayout(FakeGame game)
    {
        var page = new PageScript();

        page.Live(true, "F7");
        page.OpenLayout();
        page.Layout(BarView(game));

        return page;
    }

    private static FakeGame InWave()
    {
        var game = Home();
        game.IsWaveLocked = true;

        return game;
    }

    private static string Label(PageScript page, string action) => page.Text($"barButton('{action}').textContent");

    // ===== What the bar shows =====

    [Fact]
    public void In_Layout_the_bar_shows_the_panels_counts_and_a_way_to_the_list()
    {
        var page = InLayout(Home());

        Assert.Equal("Repair all (2)", Label(page, "repairall"));
        Assert.Equal("Clear all broken (1)", Label(page, "clearbroken"));
        Assert.Equal("Defense list (F7)", Label(page, "toggle"));
    }

    [Fact]
    public void In_a_chinese_game_the_bar_takes_the_words_the_plugin_sends()
    {
        var page = new PageScript();

        page.Run(Texts.Words.Script(isChinese: true));
        page.Live(true, "F7");
        page.OpenLayout();
        page.Layout(BarView(Home()));

        Assert.Equal("全部修理（2）", Label(page, "repairall"));
        Assert.Equal("清除全部损毁（1）", Label(page, "clearbroken"));
        Assert.Equal("防御列表（F7）", Label(page, "toggle"));
    }

    [Fact]
    public void The_hud_button_goes_on_top_of_the_tool_column_and_carries_its_place_for_the_toolkits_layout()
    {
        var page = new PageScript();

        page.Run("openHud()");
        page.Live(true, "F7");
        page.Poll();

        Assert.True(page.Is("hudButton().parentNode.firstChild === hudButton()"));
        Assert.Equal("40", page.Text("hudButton().getAttribute('data-etk-dock')"));
    }

    [Fact]
    public void An_unbound_panel_key_is_left_out_of_the_hud_tip_and_the_layout_button()
    {
        var page = new PageScript();

        page.OpenLayout();
        page.Run("openHud()");
        page.Live(true, "");
        page.Layout(BarView(Home()));
        page.Poll();

        Assert.True(page.Is("hudButton()"));
        Assert.False(page.Is("hudButton().querySelector('.entry-tip-key')"));
        Assert.Equal("Defense list", Label(page, "toggle"));
    }

    [Fact]
    public void A_bound_panel_key_shows_in_the_hud_tip()
    {
        var page = new PageScript();

        page.Run("openHud()");
        page.Live(true, "F7");
        page.Poll();

        Assert.Equal("F7", page.Text("hudButton().querySelector('.entry-tip-key').textContent"));
    }

    [Fact]
    public void A_Layout_page_the_game_draws_after_the_view_arrived_gets_the_bar_on_the_next_check()
    {
        var page = new PageScript();

        page.Live(true, "F7");
        page.Layout(BarView(Home()));
        page.OpenLayout();

        Assert.False(page.Is("bar()"));

        page.Poll();

        Assert.Equal("Repair all (2)", Label(page, "repairall"));
    }

    [Fact]
    public void Leaving_Layout_takes_the_bar_away()
    {
        var page = InLayout(Home());

        Assert.True(page.Is("bar()"));

        page.Layout(null);

        Assert.False(page.Is("bar()"));
    }

    [Fact]
    public void Leaving_the_game_takes_the_bar_away()
    {
        var page = InLayout(Home());

        Assert.True(page.Is("bar()"));

        page.Live(false, "F7");

        Assert.False(page.Is("bar()"));
    }

    /// <summary>Drawing the bar again would reset the game's hover and press state on it at every page check.</summary>
    [Fact]
    public void The_page_check_leaves_a_drawn_bar_alone()
    {
        var page = InLayout(Home());

        page.Run("var drawn = bar()");
        page.Poll();
        page.Poll();

        Assert.True(page.Is("bar() === drawn"));
    }

    /// <summary>The plugin can say the same thing again; a bar that would read the same must stay as drawn, with its hover and press state.</summary>
    [Fact]
    public void The_same_game_state_and_bar_view_sent_again_leave_the_bar_alone()
    {
        var game = Home();
        var page = InLayout(game);

        page.Run("var drawn = bar()");
        page.Live(true, "F7");
        page.Layout(BarView(game));
        page.Poll();

        Assert.True(page.Is("bar() === drawn"));

        page.Live(true, "F8");

        Assert.False(page.Is("bar() === drawn"));
        Assert.Equal("Defense list (F8)", Label(page, "toggle"));
    }

    [Fact]
    public void New_counts_redraw_the_bar()
    {
        var game = Home();
        var page = InLayout(game);

        game.Defenses.Add(Def(4, cur: 0, broken: true));
        page.Layout(BarView(game));

        Assert.Equal("Repair all (3)", Label(page, "repairall"));
        Assert.Equal("Clear all broken (2)", Label(page, "clearbroken"));
    }

    // ===== Pressing it =====

    [Fact]
    public void The_bars_buttons_ask_for_the_same_commands_as_the_panels()
    {
        var page = InLayout(Home());

        page.Click("barButton('repairall')");
        page.Status("Repairing 2 defenses.");
        page.Click("barButton('clearbroken')");
        page.Status("Clearing 1 broken defense.");
        page.Click("barButton('toggle')");

        Assert.Equal(new PageCommand[] { new PageCommand.RepairAll(), new PageCommand.ClearBroken(), new PageCommand.Toggle() }, page.Sent);
    }

    /// <summary>The game's click-through dispatches on whatever is under the pointer, which can be a corner mark.</summary>
    [Fact]
    public void A_click_on_a_buttons_corner_mark_presses_the_button()
    {
        var page = InLayout(Home());

        page.Click("barButton('repairall').firstChild");

        Assert.Equal(new PageCommand[] { new PageCommand.RepairAll() }, page.Sent);
    }

    /// <summary>
    /// The game skips disabled elements when it notes where a page is clickable, so a greyed button needs something
    /// around it the game does note, or a click on it (or between the buttons) lands on the world behind Layout.
    /// </summary>
    [Fact]
    public void Greyed_buttons_and_the_gaps_between_them_still_catch_clicks_for_the_game()
    {
        var page = InLayout(InWave());

        Assert.True(page.Is("barButton('repairall').disabled"));
        Assert.True(page.Is("isCoveredForClicks(barButton('repairall'))"));
        Assert.True(page.Is("isCoveredForClicks(barButton('clearbroken'))"));
        Assert.True(page.Is("isCoveredForClicks(bar().firstChild)"));
    }

    [Fact]
    public void During_a_wave_a_click_on_a_greyed_button_sends_nothing_and_the_bar_says_why()
    {
        var page = InLayout(InWave());

        page.Click("barButton('repairall')");
        page.Click("barButton('clearbroken')");
        page.Click("barButton('toggle')");

        Assert.Equal(new PageCommand[] { new PageCommand.Toggle() }, page.Sent);
        Assert.Equal(Texts.WaveLocked.En, page.Text("bar().querySelector('.dm-lb-note').textContent"));
    }

    /// <summary>A press holds the buttons until its answer; opening or shutting the panel gets no answer, so it must not.</summary>
    [Fact]
    public void The_list_button_still_opens_the_panel_while_a_press_waits_for_its_answer()
    {
        var page = InLayout(Home());

        page.Click("barButton('repairall')");
        page.Click("barButton('clearbroken')");
        page.Click("barButton('toggle')");

        Assert.Equal(new PageCommand[] { new PageCommand.RepairAll(), new PageCommand.Toggle() }, page.Sent);
    }

    [Fact]
    public void The_panels_close_button_still_works_while_a_press_from_the_bar_waits_for_its_answer()
    {
        var game = Home();
        var page = InLayout(game);

        page.Open(PanelView(game));
        page.Click("barButton('repairall')");
        page.Click("panelButton('close')");

        Assert.Equal(new PageCommand[] { new PageCommand.RepairAll(), new PageCommand.Close() }, page.Sent);
    }

    // ===== The panel =====

    /// <summary>Row 1 along the house at z 0, row 2 behind it at z -0.7, three squares each; the last square of row 2 is not the player's yet.</summary>
    private static Yard TwoRows(int price = 50) => new(
        new[]
        {
            new YardSquare("a", 1, -1.4, 0, true, 0), new YardSquare("b", 1, -0.7, 0, true, 0), new YardSquare("c", 1, 0, 0, true, 0),
            new YardSquare("d", 2, -1.4, -0.7, true, 0), new YardSquare("e", 2, -0.7, -0.7, true, 0), new YardSquare("f", 2, 0, -0.7, false, price),
        },
        new[] { new WallFeature(WallFeatureKind.Door, -0.35) });

    private static Defense Tesla(long id, double x, double z) => Def(id, x: x, z: z, name: "Tesla coil") with { Power = new DefensePower(IsOn: true, IsOperational: true) };

    /// <summary>Two damaged defenses in row 1 (one a powered Tesla coil) and an intact one in row 2.</summary>
    private static FakeGame Yard(bool isChinese = false, int price = 50) => new()
    {
        IsChinese = isChinese,
        Yard = TwoRows(price),
        Defenses = { Tesla(1, -1.4, 0), Def(2, x: 0, z: 0), Def(3, x: -0.7, z: -0.7, cur: 100) },
    };

    private static readonly PanelSettings Settings = new("F7", LayoutControls: true, PowerMode.WaveOnly, ProximityRange: 15, CrawlerDodge: 0.3f, ArmoredCrawlerDodge: 1f, AttackRate: 1f);

    private static string YardView(FakeGame game) =>
        DefenseView.Of(game.Read(), new PowerPolicy(PowerSettings.None, PowerMode.WaveOnly), game.IsChinese, Settings) ?? throw new InvalidOperationException("no panel view");

    private static PageScript OpenYard(bool isChinese = false, int price = 50)
    {
        var page = new PageScript();

        if (isChinese) page.Run(Texts.Words.Script(isChinese: true));

        page.Open(YardView(Yard(isChinese, price)));

        return page;
    }

    private static string Count(PageScript page, string selector) => page.Text($"document.querySelectorAll('{selector}').length");

    [Fact]
    public void The_yard_is_drawn_as_its_squares_with_a_number_on_each_row_saying_how_many_wait_for_repair()
    {
        var page = OpenYard();

        Assert.Equal("6", Count(page, ".dm-cell"));
        Assert.Equal("3", Count(page, ".dm-def"));
        Assert.Equal("1", Count(page, ".dm-cell.dm-buy"));
        Assert.Equal("12", page.Text("document.querySelectorAll('.dm-rlab')[0].textContent"));
        Assert.Equal("2", page.Text("document.querySelectorAll('.dm-rlab')[1].textContent"));
        Assert.Equal("Door", page.Text("document.querySelector('.dm-door').textContent"));
    }

    [Fact]
    public void A_defense_on_two_squares_is_drawn_on_both_and_waits_once_in_each_row_it_reaches()
    {
        // Placed on a, it reaches back to d. It stands a little nearer a, so only its square names put it on d.
        var game = new FakeGame { Yard = TwoRows(), Defenses = { Def(1, x: -1.4, z: -0.3) with { Squares = new[] { "a", "d" } } } };
        var page = new PageScript();

        page.Open(YardView(game));

        Assert.Equal("2", Count(page, ".dm-def"));
        Assert.Equal("11", page.Text("document.querySelectorAll('.dm-rlab')[0].textContent"));
        Assert.Equal("21", page.Text("document.querySelectorAll('.dm-rlab')[1].textContent"));
    }

    [Fact]
    public void A_door_or_window_spans_the_three_squares_centred_on_it_the_way_its_sandbags_cover_it()
    {
        var squares = Enumerable.Range(0, 7).Select(i => new YardSquare("s" + i, 1, i * 0.7, 0, true, 0)).ToArray();
        var game = new FakeGame { Yard = new Yard(squares, new[] { new WallFeature(WallFeatureKind.Window, 0.7), new WallFeature(WallFeatureKind.Door, 2.8) }) };
        var page = new PageScript();

        page.Open(YardView(game));

        // Square n is grid column n + 1, after the row number column.
        Assert.Equal("2 / 5", page.Text("document.querySelector('.dm-window').style.gridColumn"));
        Assert.Equal("5 / 8", page.Text("document.querySelector('.dm-door').style.gridColumn"));
    }

    [Fact]
    public void Picking_a_defense_shows_it_and_its_power_choices_set_it_alone_or_send_it_back_to_its_type()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('pick', '1')");

        Assert.Equal("Row 1, square 1", page.Text("document.querySelector('.dm-ihd').querySelector('.ex-soft').textContent"));
        Assert.Equal("Same as every Tesla coil (Wave only)", page.Text("panelButtonWith('power', '1|none').textContent"));
        Assert.True(page.Is("panelButtonWith('power', '1|none').classList.contains('on')"));

        page.Click("panelButtonWith('power', '1|Proximity')");
        page.Status("Tesla coil set to Proximity.");
        page.Click("panelButtonWith('power', '1|none')");

        Assert.Equal(new PageCommand[] { new PageCommand.Power(1, PowerMode.Proximity), new PageCommand.Power(1, null) }, page.Sent);
    }

    /// <summary>Picking, tabs and going back only change what the panel shows, so they send nothing and are never held by a press.</summary>
    [Fact]
    public void Picking_and_switching_tabs_send_nothing_and_still_work_while_a_press_waits_for_its_answer()
    {
        var page = OpenYard();

        page.Click("panelButton('repairall')");
        page.Click("panelButtonWith('pick', '2')");

        Assert.True(page.Is("panelButtonWith('remove', '2')"));

        page.Click("panelButton('back')");
        page.Click("panelButtonWith('tab', 'settings')");

        Assert.True(page.Is("document.querySelector('.dm-sgrid')"));
        Assert.Equal(new PageCommand[] { new PageCommand.RepairAll() }, page.Sent);
    }

    [Fact]
    public void A_row_number_opens_the_row_and_its_button_repairs_just_that_row()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('row', '1')");

        Assert.Equal("Repair row 1 (2)", page.Text("panelButton('repairrow').textContent"));

        page.Click("panelButton('repairrow')");

        Assert.Equal(new PageCommand[] { new PageCommand.RepairRow(1) }, page.Sent);
    }

    [Fact]
    public void A_straight_row_says_how_far_it_is_from_the_house()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('row', '1')");

        Assert.Equal("Against the house", page.Text("document.querySelector('.dm-ihd').querySelector('.ex-soft').textContent"));
    }

    [Theory]
    [InlineData("2", "1 row out from the house")]
    [InlineData("3", "2 rows out from the house")]
    public void A_row_further_out_counts_the_rows_to_the_house(string row, string says)
    {
        var yard = new Yard(
            new[] { new YardSquare("a", 1, 0, 0, true, 0), new YardSquare("b", 2, 0, -0.7, true, 0), new YardSquare("c", 3, 0, -1.4, true, 0) },
            Array.Empty<WallFeature>());
        var page = new PageScript();

        page.Open(YardView(new FakeGame { Yard = yard, Defenses = { Def(1, x: 0, z: 0) } }));
        page.Click($"panelButtonWith('row', '{row}')");

        Assert.Equal(says, page.Text("document.querySelector('.dm-ihd').querySelector('.ex-soft').textContent"));
    }

    [Fact]
    public void A_yard_round_a_corner_leaves_the_places_with_no_square_blank_and_counts_only_a_row_s_own_squares()
    {
        var page = new PageScript();

        page.Open(YardView(new FakeGame { Yard = YardTests.Corner() }));

        Assert.Equal("2", Count(page, ".dm-cell.dm-gap"));
        Assert.True(page.Is("document.querySelector('.dm-gap').getAttribute('data-act') == null"));

        page.Click("panelButtonWith('row', '1')");

        // Row 1 holds two squares, not one for each of the four columns, and its number is no distance from the house.
        Assert.Equal("Defenses: 0. Your squares: 1 of 2.", page.Text("document.querySelector('.dm-desc').textContent").Split(" The other")[0]);
        Assert.Equal("0", page.Text("document.querySelector('.dm-ihd').querySelectorAll('small').length"));
    }

    [Fact]
    public void A_square_not_yet_yours_says_its_price()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('cell', '2:3')");

        Assert.Equal("Unlock it from the Layout screen for 50 Survival Points.", page.Text("document.querySelector('.dm-desc').textContent"));
        Assert.Empty(page.Sent);
    }

    /// <summary>The place counts are a list, and the note on an empty square is two sentences.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_empty_square_joins_its_counts_and_sentences_the_way_the_game_language_does(bool isChinese)
    {
        var words = Texts.Page.ToDictionary(word => word.Key, word => word.Phrase.Pick(isChinese));
        var comma = isChinese ? "\u3001" : ", ";
        var gap = isChinese ? "" : " ";
        var game = Yard(isChinese);
        game.Packages.Add(new DefensePackage(36005, "Spikes", null, new long[] { 7, 8 }, 1));
        var page = new PageScript();

        if (isChinese) page.Run(Texts.Words.Script(isChinese: true));

        page.Open(YardView(game));
        page.Click("panelButtonWith('cell', '1:2')");

        Assert.Equal(words["inYard"].Replace("{0}", "2") + comma + words["inBank"].Replace("{0}", "1"), page.Text("installRows()[0].querySelector('small').textContent"));

        var empty = OpenYard(isChinese);

        empty.Click("panelButtonWith('cell', '1:2')");

        Assert.Equal(words["noPackages"] + gap + words["buildHere"], empty.Text("document.querySelector('.dm-desc').textContent"));
    }

    [Fact]
    public void An_empty_square_of_yours_lists_the_packed_defenses_and_installing_one_sends_the_square_and_the_defense()
    {
        var game = Yard();
        game.Packages.Add(new DefensePackage(36005, "Spikes", null, new long[] { 7, 8 }, 1));
        game.Packages.Add(new DefensePackage(36007, "Barbed wire", null, Array.Empty<long>(), 3));
        var page = new PageScript();
        page.Open(YardView(game));

        page.Click("panelButtonWith('cell', '1:2')");

        Assert.Equal("Install a packed defense here:", page.Text("document.querySelector('.dm-desc').textContent"));
        Assert.Equal("2 in the yard, 1 in Package Bank", page.Text("installRows()[1].querySelector('small').textContent"));
        Assert.Equal("3 in Package Bank", page.Text("installRows()[0].querySelector('small').textContent"));

        page.Click("panelButtonWith('install', 'b|36005')");

        Assert.Equal(new PageCommand[] { new PageCommand.Install("b", 36005) }, page.Sent);
    }

    [Fact]
    public void An_empty_square_with_no_package_anywhere_points_to_the_layout_screen()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('cell', '1:2')");

        Assert.Equal("No defense packages in the yard or in Package Bank. Build a defense here from the Layout screen.", page.Text("document.querySelector('.dm-desc').textContent"));
        Assert.Empty(page.Sent);
    }

    [Fact]
    public void The_power_tab_sets_a_whole_type_or_sends_it_back_to_the_global_mode()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('tab', 'power')");

        Assert.Equal("Global (Wave only)", page.Text("panelButtonWith('powertype', '1|none').textContent"));

        page.Click("panelButtonWith('powertype', '1|AlwaysOn')");
        page.Status("Every Tesla coil set to Always on.");
        page.Click("panelButtonWith('powertype', '1|none')");

        Assert.Equal(new PageCommand[] { new PageCommand.PowerType(1, PowerMode.AlwaysOn), new PageCommand.PowerType(1, null) }, page.Sent);
    }

    [Fact]
    public void The_settings_tab_steps_a_value_flips_a_toggle_and_greys_a_step_past_the_end()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('tab', 'settings')");

        Assert.Equal("15 m", page.Text("document.querySelectorAll('.dm-stepper')[0].querySelector('b').textContent"));
        Assert.Equal("30%", page.Text("document.querySelectorAll('.dm-stepper')[1].querySelector('b').textContent"));
        Assert.True(page.Is("panelButtonWith('set', 'armoredcrawlerdodge|1.05').disabled"));

        page.Click("panelButtonWith('set', 'proximityrange|16')");
        page.Status("Setting saved.");
        page.Click("panelButtonWith('set', 'crawlerdodge|0.25')");
        page.Status("Setting saved.");
        page.Click("panelButtonWith('set', 'layoutcontrols|0')");
        page.Status("Setting saved.");
        page.Click("panelButtonWith('set', 'defaultmode|Proximity')");
        page.Status("Setting saved.");
        page.Click("panelButtonWith('set', 'wavework|1')");
        page.Status("Setting saved.");
        page.Click("panelButtonWith('set', 'fortunlock|1')");

        Assert.Equal(
            new PageCommand[]
            {
                new PageCommand.Setting(new SettingChange.ProximityRange(16)),
                new PageCommand.Setting(new SettingChange.CrawlerDodge(0.25f)),
                new PageCommand.Setting(new SettingChange.LayoutControls(false)),
                new PageCommand.Setting(new SettingChange.DefaultMode(PowerMode.Proximity)),
                new PageCommand.Setting(new SettingChange.AllowDuringWaves(true)),
                new PageCommand.Setting(new SettingChange.Unlock(UnlockGroup.Fortifications, true)),
            },
            page.Sent);
    }

    [Fact]
    public void In_a_chinese_game_the_panel_is_labelled_in_chinese()
    {
        var page = OpenYard(isChinese: true);

        Assert.Equal("空地2", page.Text("panelButtonWith('tab', 'yard').textContent"));

        page.Click("panelButtonWith('pick', '1')");

        Assert.Equal("第 1 行，第 1 格", page.Text("document.querySelector('.dm-ihd').querySelector('.ex-soft').textContent"));
        Assert.Equal("与所有Tesla coil相同（仅尸潮）", page.Text("panelButtonWith('power', '1|none').textContent"));
        Assert.Equal("丧尸靠近", page.Text("panelButtonWith('power', '1|Proximity').textContent"));
    }

    [Fact]
    public void Without_a_grid_every_defense_is_still_listed_and_can_be_picked()
    {
        var game = Home();
        var page = new PageScript();

        page.Open(PanelView(game));

        Assert.Equal("3", Count(page, ".dm-cell"));

        page.Click("panelButtonWith('pick', '2')");

        Assert.Equal("Not on the yard grid", page.Text("document.querySelector('.dm-ihd').querySelector('.ex-soft').textContent"));
    }

    // ===== Ammo, upgrades and the list of all defenses =====

    /// <summary>A yard with an upgradable wall that is damaged, one that is whole, and a gun low on nails.</summary>
    private static FakeGame Armed() => new()
    {
        Yard = TwoRows(),
        Stock = { [Wood] = 9, [Nail] = 30 },
        Kinds = { [36001] = Upgradable() },
        Defenses = { Def(1, -1.4, 0), Def(2, x: 0, z: 0, cur: 100), Gun(3, needed: 16) with { ConfigId = 36012, Position = new Spot(-0.7, 0, -0.7) } },
    };

    private static PageScript OpenArmed(FakeGame game)
    {
        var page = new PageScript();

        page.Open(YardView(game));

        return page;
    }

    [Fact]
    public void A_gun_shows_its_ammo_and_reload_sends_it()
    {
        var page = OpenArmed(Armed());

        page.Click("panelButtonWith('pick', '3')");

        Assert.Equal("4 / 20", page.Text("panelButtonWith('reload', '3').parentElement.querySelector('.dm-hpl').querySelector('b').textContent"));

        page.Click("panelButtonWith('reload', '3')");

        Assert.Equal(new PageCommand[] { new PageCommand.Reload(3) }, page.Sent);
    }

    [Fact]
    public void With_nothing_picked_reload_all_counts_what_is_not_full_and_sends_it()
    {
        var page = OpenArmed(Armed());

        Assert.Contains("Reload all (1)", page.Text("panelButtonWith('reloadall', null).textContent"));

        page.Click("panelButtonWith('reloadall', null)");

        Assert.Equal(new PageCommand[] { new PageCommand.ReloadAll() }, page.Sent);
    }

    [Fact]
    public void Upgrade_asks_once_before_it_spends()
    {
        var page = OpenArmed(Armed());

        page.Click("panelButtonWith('pick', '1')");
        page.Click("panelButtonWith('askupgrade', '1')");

        Assert.Empty(page.Sent);
        Assert.True(page.Is("panelButtonWith('upgrade', '1')"));

        page.Click("panelButtonWith('noupgrade', null)");

        Assert.False(page.Is("panelButtonWith('upgrade', '1')"));

        page.Click("panelButtonWith('askupgrade', '1')");
        page.Click("panelButtonWith('upgrade', '1')");

        Assert.Equal(new PageCommand[] { new PageCommand.Upgrade(1) }, page.Sent);
    }

    [Fact]
    public void The_question_about_an_upgrade_goes_away_when_another_defense_is_picked()
    {
        var page = OpenArmed(Armed());

        page.Click("panelButtonWith('pick', '1')");
        page.Click("panelButtonWith('askupgrade', '1')");
        page.Click("panelButtonWith('pick', '2')");
        page.Click("panelButtonWith('pick', '1')");

        Assert.False(page.Is("panelButtonWith('upgrade', '1')"));
    }

    [Fact]
    public void Stats_show_the_next_level_beside_the_number_now()
    {
        var page = OpenArmed(Armed());

        page.Click("panelButtonWith('pick', '1')");

        Assert.Equal("12 \u2192 18", page.Text("document.querySelector('.dm-stats').querySelector('b').textContent"));
    }

    [Fact]
    public void The_list_tab_groups_the_defenses_by_type_and_its_filters_leave_out_the_rest()
    {
        var page = OpenArmed(Armed());

        page.Click("panelButtonWith('tab', 'list')");

        Assert.Equal("3", page.Text("cards().length"));

        page.Click("panelButtonWith('filter', 'lowAmmo')");

        Assert.Equal("3", page.Text("cards().join()"));

        page.Click("panelButtonWith('filter', 'needsRepair')");

        Assert.Equal("1", page.Text("cards().join()"));

        page.Click("panelButtonWith('filter', 'all')");

        Assert.Equal("3", page.Text("cards().length"));
        Assert.Empty(page.Sent);
    }

    /// <summary>A yard full of defenses must open fast, so the list draws a first part and the rest as the player scrolls.</summary>
    [Fact]
    public void A_long_list_draws_forty_defenses_first()
    {
        var game = new FakeGame { Yard = TwoRows() };

        for (var i = 1; i <= 90; i++) game.Defenses.Add(Def(i, x: i));

        var page = OpenArmed(game);

        page.Click("panelButtonWith('tab', 'list')");

        Assert.Equal("40", page.Text("cards().length"));
    }

    // ===== Buying and moving from the panel =====

    private static readonly PanelSettings WithActions = Settings with { LayoutActions = true };

    private static PageScript OpenWithActions(FakeGame game)
    {
        var page = new PageScript();

        page.Open(DefenseView.Of(game.Read(), new PowerPolicy(PowerSettings.None, PowerMode.WaveOnly), game.IsChinese, WithActions) ?? throw new InvalidOperationException("no panel view"));

        return page;
    }

    private static string Desc(PageScript page) => page.Text("document.querySelector('.dm-desc').textContent");

    [Fact]
    public void With_the_setting_off_the_panel_offers_no_buy_no_move_and_no_planned_list()
    {
        var game = Yard();
        game.Plans.Add(new QueuedPlan(PlanKind.Move, 3, "d", "Defense 3", null));
        var page = new PageScript();
        page.Open(YardView(game));

        Assert.Equal("0", Count(page, ".dm-plist"));
        Assert.Equal("0", Count(page, ".dm-cell.dm-plan"));

        page.Click("panelButtonWith('cell', '2:3')");

        Assert.False(page.Is("panelButton('askbuy')"));

        page.Click("panelButtonWith('pick', '2')");

        Assert.False(page.Is("panelButton('startmove')"));
    }

    [Fact]
    public void Buying_a_square_says_its_price_and_the_points_and_asks_once_before_it_spends()
    {
        var page = OpenWithActions(Yard());

        page.Click("panelButtonWith('cell', '2:3')");

        Assert.Equal("It costs 50 Survival Points. You have 100.", Desc(page));

        page.Click("panelButton('askbuy')");

        Assert.Equal("Spend 50 Survival Points on this square?", Desc(page));
        Assert.Empty(page.Sent);

        page.Click("panelButton('buy')");

        Assert.Equal(new PageCommand[] { new PageCommand.Buy("f") }, page.Sent);
    }

    [Fact]
    public void Saying_no_to_the_question_spends_nothing_and_goes_back_to_the_price()
    {
        var page = OpenWithActions(Yard());

        page.Click("panelButtonWith('cell', '2:3')");
        page.Click("panelButton('askbuy')");
        page.Click("panelButton('nobuy')");

        Assert.Equal("It costs 50 Survival Points. You have 100.", Desc(page));
        Assert.Empty(page.Sent);
    }

    [Fact]
    public void A_price_of_one_point_says_point_not_points()
    {
        var row = OpenYard(price: 1);
        row.Click("panelButtonWith('row', '2')");
        Assert.EndsWith(" The other squares cost 1 Survival Point each.", Desc(row));

        var locked = OpenYard(price: 1);
        locked.Click("panelButtonWith('cell', '2:3')");
        Assert.Equal("Unlock it from the Layout screen for 1 Survival Point.", Desc(locked));

        var page = OpenWithActions(Yard(price: 1));
        page.Click("panelButtonWith('cell', '2:3')");
        Assert.Equal("It costs 1 Survival Point. You have 100.", Desc(page));

        page.Click("panelButton('askbuy')");
        Assert.Equal("Spend 1 Survival Point on this square?", Desc(page));
    }

    [Fact]
    public void A_row_with_two_prices_lists_both()
    {
        var yard = new Yard(
            new[] { new YardSquare("a", 1, -0.7, 0, true, 0), new YardSquare("e", 2, -0.7, -0.7, false, 5), new YardSquare("f", 2, 0, -0.7, false, 50) },
            Array.Empty<WallFeature>());
        var page = new PageScript();

        page.Open(YardView(new FakeGame { Yard = yard }));
        page.Click("panelButtonWith('row', '2')");

        Assert.EndsWith(" The other squares cost 5 / 50 Survival Points each.", Desc(page));
    }

    [Fact]
    public void A_chinese_game_says_a_one_point_price_from_the_words_the_plugin_sends()
    {
        var page = OpenYard(isChinese: true, price: 1);

        page.Click("panelButtonWith('cell', '2:3')");

        Assert.Equal("可在「规划模式」中花费 1 生存点解锁。", Desc(page));
    }

    [Fact]
    public void A_square_the_player_cannot_pay_for_has_buy_greyed_with_the_reason_under_it()
    {
        var game = Yard();
        game.SurvivalPoints = 10;
        var page = OpenWithActions(game);

        page.Click("panelButtonWith('cell', '2:3')");
        page.Click("panelButton('askbuy')");

        Assert.True(page.Is("panelButton('askbuy').disabled"));
        Assert.Equal("Not enough Survival Points, you have 10", page.Text("document.querySelector('.dm-why').textContent"));
        Assert.Equal("It costs 50 Survival Points. You have 10.", Desc(page));
        Assert.Empty(page.Sent);
    }

    [Fact]
    public void Move_then_a_square_sends_the_defense_and_that_square()
    {
        var page = OpenWithActions(Yard());

        page.Click("panelButtonWith('pick', '2')");
        page.Click("panelButton('startmove')");

        Assert.Equal("Click one of your squares to move Defense 2 there.", page.Text("document.querySelector('.dm-hint').textContent"));
        Assert.Equal("Stop moving", page.Text("panelButton('stopmove').textContent"));
        Assert.Empty(page.Sent);

        page.Click("panelButtonWith('cell', '2:1')");

        Assert.Equal(new PageCommand[] { new PageCommand.Move(2, "d") }, page.Sent);
        Assert.Equal("Click a defense, a row number or a square", page.Text("document.querySelector('.dm-hint').textContent"));
    }

    [Fact]
    public void Moving_onto_another_defense_or_a_square_not_yours_is_sent_for_the_game_and_the_plugin_to_answer()
    {
        var page = OpenWithActions(Yard());

        page.Click("panelButtonWith('pick', '2')");
        page.Click("panelButton('startmove')");
        page.Click("panelButtonWith('pick', '3')");
        page.Status("Moving Defense 2.");
        page.Click("panelButton('startmove')");
        page.Click("panelButtonWith('cell', '2:3')");

        Assert.Equal(new PageCommand[] { new PageCommand.Move(2, "e"), new PageCommand.Move(2, "f") }, page.Sent);
    }

    [Fact]
    public void Clicking_the_moving_defense_or_stop_moving_lets_the_move_go_without_sending_anything()
    {
        var page = OpenWithActions(Yard());

        page.Click("panelButtonWith('pick', '2')");
        page.Click("panelButton('startmove')");
        page.Click("panelButtonWith('pick', '2')");

        Assert.True(page.Is("panelButton('startmove')"));

        page.Click("panelButton('startmove')");
        page.Click("panelButton('stopmove')");
        page.Click("panelButtonWith('cell', '2:1')");

        Assert.Empty(page.Sent);
    }

    [Fact]
    public void A_planned_move_shows_on_its_square_and_in_the_planned_list_and_its_cancel_sends_the_plan()
    {
        var game = Yard();
        game.Plans.Add(new QueuedPlan(PlanKind.Move, 3, "d", "Defense 3", null));
        var page = OpenWithActions(game);

        Assert.True(page.Is("panelButtonWith('cell', '2:1').classList.contains('dm-plan')"));
        Assert.Equal("Move Defense 3 to row 2, square 1", page.Text("document.querySelector('.dm-plist').querySelector('b').textContent"));

        page.Click("panelButtonWith('cancel', 'move|3')");

        Assert.Equal(new PageCommand[] { new PageCommand.Cancel(PlanKind.Move, 3) }, page.Sent);
    }

    [Fact]
    public void A_defense_with_a_move_planned_has_move_greyed_and_says_why()
    {
        var game = Yard();
        game.Plans.Add(new QueuedPlan(PlanKind.Move, 3, "d", "Defense 3", null));
        var page = OpenWithActions(game);

        page.Click("panelButtonWith('pick', '3')");

        Assert.True(page.Is("panelButton('startmove').disabled"));
        Assert.Equal("A move is planned already. Cancel it under Planned to pick a new square.", page.Text("document.querySelector('.dm-why').textContent"));
    }

    [Fact]
    public void In_a_wave_move_is_greyed_but_a_plan_can_still_be_cancelled()
    {
        var game = Yard();
        game.IsWaveLocked = true;
        game.Plans.Add(new QueuedPlan(PlanKind.Install, 900, "b", "Spikes", null));
        var page = OpenWithActions(game);

        page.Click("panelButtonWith('cancel', 'install|900')");
        page.Click("panelButtonWith('pick', '2')");

        Assert.True(page.Is("panelButton('startmove').disabled"));
        Assert.Equal(new PageCommand[] { new PageCommand.Cancel(PlanKind.Install, 900) }, page.Sent);
    }

    [Fact]
    public void The_settings_tab_turns_buying_and_moving_on()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('tab', 'settings')");
        page.Click("panelButtonWith('set', 'layoutactions|1')");

        Assert.Equal(new PageCommand[] { new PageCommand.Setting(new SettingChange.LayoutActions(true)) }, page.Sent);
    }

    // ===== Refreshing the open panel =====

    /// <summary>A view as the plugin sends it: trimmed to the rows the page does not hold yet, and then held by it.</summary>
    private static string Through(ViewDelta delta, string view)
    {
        var next = delta.Next(view);
        delta.Sent();

        return next;
    }

    /// <summary>Drawing every square and list row again each second was most of what a refresh cost the page.</summary>
    [Fact]
    public void A_refresh_keeps_the_squares_that_did_not_change_and_draws_the_changed_defense_again()
    {
        var game = Yard();
        var delta = new ViewDelta();
        var page = new PageScript();

        page.Open(Through(delta, YardView(game)));
        page.Run("var intact = panelButtonWith('pick', '3'); var hit = panelButtonWith('pick', '2'); var forSale = panelButtonWith('cell', '2:3')");

        game.Defenses[1] = Def(2, x: 0, z: 0, cur: 10);
        page.Show(Through(delta, YardView(game)));

        Assert.True(page.Is("panelButtonWith('pick', '3') === intact"));
        Assert.True(page.Is("panelButtonWith('cell', '2:3') === forSale"));
        Assert.False(page.Is("panelButtonWith('pick', '2') === hit"));
        Assert.Empty(page.Sent);
    }

    /// <summary>Rows sent as their ids and nodes kept from the last drawing must come out exactly as a whole view drawn fresh.</summary>
    [Fact]
    public void A_refresh_sent_as_changed_rows_draws_the_panel_exactly_as_the_whole_view_would()
    {
        var game = Yard();
        var delta = new ViewDelta();
        var trimmed = new PageScript();

        trimmed.Open(Through(delta, YardView(game)));
        trimmed.Click("panelButtonWith('row', '1')");
        game.Defenses[1] = Def(2, x: 0, z: 0, cur: 10);
        trimmed.Show(Through(delta, YardView(game)));

        var whole = new PageScript();

        whole.Open(YardView(game));
        whole.Click("panelButtonWith('row', '1')");

        Assert.Equal(whole.Text("drawingOf(document.querySelector('#dm-root'))"), trimmed.Text("drawingOf(document.querySelector('#dm-root'))"));
    }

    private static string View(FakeGame game, PanelSettings settings) =>
        DefenseView.Of(game.Read(), new PowerPolicy(PowerSettings.None, PowerMode.WaveOnly), game.IsChinese, settings) ?? throw new InvalidOperationException("no panel view");

    /// <summary>
    /// An open defense is kept while its row is the same, so the rest of what it shows must draw it again: a wave greys
    /// Move, the setting shows Move, and a planned move greys it and says why. The defense waits for a repair, so none
    /// of these changes its row.
    /// </summary>
    [Theory]
    [InlineData("wave")]
    [InlineData("setting")]
    [InlineData("plan")]
    public void An_open_defense_draws_again_when_something_beside_its_row_changes(string change)
    {
        var game = Yard();
        var settings = change == "setting" ? Settings : WithActions;
        var delta = new ViewDelta();
        var page = new PageScript();

        game.Running.Add(new Act(Job.Repair, 2));
        page.Open(Through(delta, View(game, settings)));
        page.Click("panelButtonWith('pick', '2')");

        if (change == "wave") game.IsWaveLocked = true;
        if (change == "setting") settings = WithActions;
        if (change == "plan") game.Plans.Add(new QueuedPlan(PlanKind.Move, 2, "d", "Defense 2", null));

        page.Show(Through(delta, View(game, settings)));

        var whole = new PageScript();

        whole.Open(View(game, settings));
        whole.Click("panelButtonWith('pick', '2')");

        Assert.Equal(whole.Text("drawingOf(document.querySelector('#dm-root'))"), page.Text("drawingOf(document.querySelector('#dm-root'))"));
    }

    /// <summary>A page that missed a view cannot fill in rows sent as ids, so it asks for everything again rather than show them wrong.</summary>
    [Fact]
    public void Rows_sent_as_ids_the_page_never_got_ask_for_the_whole_view_again()
    {
        var game = Yard();
        var delta = new ViewDelta();
        var page = new PageScript();

        Through(delta, YardView(game));
        page.Open(YardView(new FakeGame { Yard = TwoRows() }));
        page.Show(Through(delta, YardView(game)));

        Assert.Equal(new PageCommand[] { new PageCommand.Resend() }, page.Sent);
        Assert.Equal("0", Count(page, ".dm-def"));
    }

    /// <summary>The head draws only from the view and the words, so a pick or another tab must not build it again; anything it shows must.</summary>
    [Fact]
    public void A_pick_or_a_tab_leaves_the_head_as_drawn_and_a_new_view_draws_it_again()
    {
        var game = Yard();
        var page = new PageScript();

        page.Open(YardView(game));
        page.Run("var logo = document.querySelector('.dm-logo')");
        page.Click("panelButtonWith('pick', '1')");

        Assert.True(page.Is("document.querySelector('.dm-logo') === logo"));

        page.Click("panelButtonWith('tab', 'power')");

        Assert.True(page.Is("document.querySelector('.dm-logo') === logo"));
        Assert.True(page.Is("panelButtonWith('tab', 'power').classList.contains('on')"));

        game.Defenses.RemoveAt(2);
        page.Show(YardView(game));

        Assert.False(page.Is("document.querySelector('.dm-logo') === logo"));
        Assert.Equal("2 placed, 5 of 6 squares are yours", page.Text("document.querySelector('.dm-ttl').querySelector('.ex-sub').textContent"));
    }

    /// <summary>Opening the panel again sends only the rows that changed while it was shut, and must draw it as a whole view would.</summary>
    [Fact]
    public void A_panel_opened_again_takes_the_rows_it_holds_as_ids_and_draws_as_the_whole_view_would()
    {
        var game = Yard();
        var delta = new ViewDelta();
        var page = new PageScript();

        page.Open(Through(delta, YardView(game)));
        page.Run("var intact = panelButtonWith('pick', '3'); window.__sldefense.close()");
        game.Defenses[1] = Def(2, x: 0, z: 0, cur: 10);

        var again = Through(delta, YardView(game));

        page.Open(again);

        Assert.DoesNotContain("{\"id\":\"3\"", again);
        Assert.True(page.Is("panelButtonWith('pick', '3') === intact"));
        Assert.Empty(page.Sent);

        var whole = new PageScript();

        whole.Open(YardView(game));

        Assert.Equal(whole.Text("drawingOf(document.querySelector('#dm-root'))"), page.Text("drawingOf(document.querySelector('#dm-root'))"));
    }

    /// <summary>
    /// Every change to the page costs the game a restyle, a layout and a repaint, so a refresh that changed nothing on
    /// the panel must make no element and put none in, move none or take none out, on every tab and panel.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("panelButtonWith('row', '1')")]
    [InlineData("panelButtonWith('pick', '1')")]
    [InlineData("panelButtonWith('cell', '2:3')")]
    [InlineData("panelButtonWith('tab', 'power')")]
    [InlineData("panelButtonWith('tab', 'settings')")]
    public void A_refresh_that_changed_nothing_leaves_the_page_untouched(string pick)
    {
        var game = Yard();
        var delta = new ViewDelta();
        var page = new PageScript();

        page.Open(Through(delta, YardView(game)));

        if (pick != "") page.Click(pick);

        page.Run("var body = document.querySelector('.dm-body'); var first = body.children[0]; var drawing = drawingOf(document.querySelector('#dm-root')); made = 0; moves = 0");
        page.Show(Through(delta, YardView(game)));

        Assert.Equal("0", page.Text("made"));
        Assert.Equal("0", page.Text("moves"));
        Assert.True(page.Is("body.children[0] === first"));
        Assert.True(page.Is("drawingOf(document.querySelector('#dm-root')) === drawing"));
    }

    /// <summary>One defense losing durability in a wave must cost one square and one list row, not the whole panel.</summary>
    [Fact]
    public void A_refresh_where_one_defense_took_damage_draws_only_its_square_and_its_repair_row_again()
    {
        var game = Yard();
        var delta = new ViewDelta();
        var page = new PageScript();

        page.Open(Through(delta, YardView(game)));
        page.Run(
            "var list = document.querySelector('.dm-rlist'); var hitRow = list.children[0]; var otherRow = list.children[1];" +
            "var hit = panelButtonWith('pick', '2'); var other = panelButtonWith('pick', '1'); var intact = panelButtonWith('pick', '3');" +
            "var yardBox = document.querySelector('.dm-yard'); var grid = document.querySelector('.dm-grid'); var label = document.querySelector('.dm-rlab');" +
            "var side = document.querySelector('.dm-side'); var logo = document.querySelector('.dm-logo')");

        game.Defenses[1] = Def(2, x: 0, z: 0, cur: 40);
        page.Show(Through(delta, YardView(game)));

        Assert.False(page.Is("panelButtonWith('pick', '2') === hit"));
        Assert.False(page.Is("list.children[0] === hitRow"));
        Assert.Equal("scaleX(0.4)", page.Text("list.children[0].querySelector('.ex-bar').children[0].style.transform"));

        foreach (var kept in new[] { "list.children[1] === otherRow", "document.querySelector('.dm-rlist') === list", "panelButtonWith('pick', '1') === other", "panelButtonWith('pick', '3') === intact", "document.querySelector('.dm-yard') === yardBox", "document.querySelector('.dm-grid') === grid", "document.querySelector('.dm-rlab') === label", "document.querySelector('.dm-side') === side", "document.querySelector('.dm-logo') === logo" })
        {
            Assert.True(page.Is(kept), kept);
        }

        var whole = new PageScript();

        whole.Open(YardView(game));

        Assert.Equal(whole.Text("drawingOf(document.querySelector('#dm-root'))"), page.Text("drawingOf(document.querySelector('#dm-root'))"));
    }

    /// <summary>A player reading down a long repair list or a big yard must not be thrown back to the top by a refresh.</summary>
    [Fact]
    public void A_refresh_keeps_where_the_lists_are_scrolled()
    {
        var game = Yard();
        var page = new PageScript();

        page.Open(YardView(game));
        page.Run("document.querySelector('.dm-rlist').scrollTop = 120; document.querySelector('.dm-yard').scrollTop = 30");
        game.Defenses[1] = Def(2, x: 0, z: 0, cur: 10);
        page.Show(YardView(game));

        Assert.Equal("120", page.Text("document.querySelector('.dm-rlist').scrollTop"));
        Assert.Equal("30", page.Text("document.querySelector('.dm-yard').scrollTop"));

        page.Click("panelButtonWith('row', '1')");

        Assert.Equal("120", page.Text("document.querySelector('.dm-rlist').scrollTop"));
    }

    /// <summary>New words change the text of everything, so nothing drawn in the old words may stay, and the lists keep their scroll.</summary>
    [Fact]
    public void New_words_draw_the_whole_panel_again_and_keep_where_the_lists_are_scrolled()
    {
        var game = Yard();
        var delta = new ViewDelta();
        var page = new PageScript();

        page.Open(Through(delta, YardView(game)));
        page.Run(
            "var list = document.querySelector('.dm-rlist'); var row = list.children[0]; var cell = panelButtonWith('pick', '3');" +
            "var yardBox = document.querySelector('.dm-yard'); var logo = document.querySelector('.dm-logo'); list.scrollTop = 80; yardBox.scrollTop = 20");
        page.Run(Texts.Words.Script(isChinese: true));
        page.Show(Through(delta, YardView(game)));

        foreach (var redrawn in new[] { "document.querySelector('.dm-rlist') === list", "document.querySelector('.dm-rlist').children[0] === row", "panelButtonWith('pick', '3') === cell", "document.querySelector('.dm-yard') === yardBox", "document.querySelector('.dm-logo') === logo" })
        {
            Assert.False(page.Is(redrawn), redrawn);
        }

        Assert.Equal("80", page.Text("document.querySelector('.dm-rlist').scrollTop"));
        Assert.Equal("20", page.Text("document.querySelector('.dm-yard').scrollTop"));

        var whole = new PageScript();

        whole.Run(Texts.Words.Script(isChinese: true));
        whole.Open(YardView(game));

        Assert.Equal(whole.Text("drawingOf(document.querySelector('#dm-root'))"), page.Text("drawingOf(document.querySelector('#dm-root'))"));
    }

    // ===== The page check =====

    /// <summary>The Toolkit's check runs four times a second for the whole session; with the button and the bar up it must not search the pages.</summary>
    [Fact]
    public void Once_the_button_and_the_bar_are_up_the_page_check_searches_nothing()
    {
        var page = new PageScript();

        page.OpenLayout();
        page.Run("openHud()");
        page.Live(true, "F7");
        page.Layout(BarView(Home()));
        page.Run("searches = 0");
        page.Poll();
        page.Poll();

        Assert.Equal("0", page.Text("searches"));
        Assert.True(page.Is("hudButton()"));
        Assert.True(page.Is("bar()"));
    }

    /// <summary>The first look at a new HUD page clears out a button an older copy of the script left there; after that, nothing.</summary>
    [Fact]
    public void Outside_a_game_the_page_check_searches_nothing()
    {
        var page = new PageScript();

        page.OpenLayout();
        page.Run("openHud()");
        page.Poll();
        page.Run("searches = 0");
        page.Poll();
        page.Poll();

        Assert.Equal("0", page.Text("searches"));
        Assert.False(page.Is("hudButton()"));
        Assert.False(page.Is("bar()"));
    }

    [Fact]
    public void A_HUD_the_game_draws_in_a_new_iframe_gets_the_button_on_the_next_check()
    {
        var page = new PageScript();

        page.Run("var old = openHud()");
        page.Live(true, "F7");
        page.Run("old.remove(); openHud()");
        page.Poll();

        Assert.True(page.Is("hudButton()"));
    }

    /// <summary>The old button still sits in the old document's column, so it looks placed unless the iframe's document is checked too.</summary>
    [Fact]
    public void A_HUD_iframe_that_loads_a_new_document_gets_the_button_on_the_next_check()
    {
        var page = new PageScript();

        page.Run("var frame = openHud()");
        page.Live(true, "F7");
        page.Run("var fresh = openHud(); frame.contentDocument = fresh.contentDocument; fresh.remove()");
        page.Poll();

        Assert.True(page.Is("frame.contentDocument.querySelector('.dm-hud-btn')"));
    }

    /// <summary>With the HUD button still in place, only the bar's own check can notice its page was drawn again.</summary>
    [Fact]
    public void A_Layout_page_the_game_draws_again_gets_the_bar_on_the_next_check()
    {
        var page = InLayout(Home());

        page.Run("openHud()");
        page.Poll();
        page.Run("document.querySelector('iframe').contentDocument = new FakeDocument(document.querySelector('iframe').src)");
        page.Poll();

        Assert.Equal("Repair all (2)", Label(page, "repairall"));
    }

    // ===== UI size (Exiled's Toolkit) =====

    /// <summary>A stand-in for the Toolkit's ExiledUi that records what each mod hands it.</summary>
    private const string FakeUi = "var handed = []; window.ExiledUi = { size: function (el, options) { handed.push({ el: el, options: options }); } }";

    /// <summary>
    /// The mask fills the screen at any zoom, so a window measured by the mask would never be shrunk to fit; the window
    /// itself is what must fit. It is handed once, however often the panel opens.
    /// </summary>
    [Fact]
    public void The_panels_window_is_what_must_fit_the_screen()
    {
        var game = Yard();
        var page = new PageScript();

        page.Run(FakeUi);
        page.Open(YardView(game));
        page.Show(YardView(game));
        page.Run("window.__sldefense.close()");
        page.Open(YardView(game));

        Assert.Equal("1", page.Text("handed.length"));
        Assert.Equal("DefenseManager", page.Text("handed[0].options.mod"));
        Assert.Equal("dm-root", page.Text("handed[0].el.id"));
        Assert.True(page.Is("handed[0].options.fit === document.querySelector('.dm-plate')"));
    }

    /// <summary>With the panel closed a result line is the plugin's Toolkit toast, so the page draws no box of its own.</summary>
    [Fact]
    public void A_result_with_the_panel_closed_draws_nothing_on_the_page()
    {
        var page = new PageScript();

        page.Run(FakeUi);
        page.Run("window.__sldefense.status('Repaired 3 devices')");

        Assert.False(page.Is("document.getElementById('dm-toast')"));
        Assert.False(page.Is("document.body.textContent.indexOf('Repaired 3 devices') >= 0"));
    }

    /// <summary>The Toolkit drops a panel taken out of its page, so the panel drawn again in its place must be handed again.</summary>
    [Fact]
    public void A_panel_drawn_again_after_the_page_lost_it_is_handed_again()
    {
        var game = Yard();
        var page = new PageScript();

        page.Run(FakeUi);
        page.Open(YardView(game));
        page.Run("document.getElementById('dm-root').remove()");
        page.Open(YardView(game));

        Assert.Equal("2", page.Text("handed.length"));
        Assert.True(page.Is("handed[1].el !== handed[0].el && handed[1].el === document.getElementById('dm-root')"));
        Assert.True(page.Is("handed[1].options.fit === document.querySelector('.dm-plate')"));
    }

    /// <summary>The Toolkit's UI size script can load after this one; the panel waits in the list it reads when it starts.</summary>
    [Fact]
    public void Before_the_toolkits_ui_size_has_loaded_the_panel_waits_for_it()
    {
        var page = new PageScript();

        page.Open(YardView(Yard()));

        Assert.Equal("1", page.Text("window.__exiledUiWait.length"));
        Assert.Equal("dm-root", page.Text("window.__exiledUiWait[0][0].id"));
        Assert.Equal("DefenseManager", page.Text("window.__exiledUiWait[0][1].mod"));
        Assert.True(page.Is("window.__exiledUiWait[0][1].fit === document.querySelector('.dm-plate')"));
    }

    // ===== Load order (Exiled's Toolkit's page API) =====

    /// <summary>The plugin sends everything again when the page says it is ready, so the page must say it once it can work.</summary>
    [Fact]
    public void With_the_Toolkit_loaded_first_the_page_says_ready_and_its_button_opens_the_panel()
    {
        var page = new PageScript(isToolkitFirst: true);

        page.Run("openHud()");
        page.Live(true, "F7");
        page.Click("hudButton()");

        Assert.True(page.HasSaidReady);
        Assert.Equal(new PageCommand[] { new PageCommand.Toggle() }, page.Sent);
    }

    /// <summary>
    /// The game can run Defense Manager's script before the Toolkit's. Until the Toolkit's arrives the page says nothing,
    /// and then it says it is ready and puts up the button and the Layout bar with what the plugin already sent.
    /// </summary>
    [Fact]
    public void With_the_page_loaded_first_it_waits_for_the_Toolkit_then_says_ready_and_shows_the_button_and_the_bar()
    {
        var page = new PageScript(isToolkitFirst: false);

        page.OpenLayout();
        page.Run("openHud()");
        page.Live(true, "F7");
        page.Layout(BarView(Home()));

        Assert.False(page.HasSaidReady);
        Assert.False(page.Is("hudButton()"));
        Assert.False(page.Is("bar()"));

        page.LoadToolkit();

        Assert.True(page.HasSaidReady);
        Assert.True(page.Is("hudButton().parentNode.firstChild === hudButton()"));
        Assert.Equal("F7", page.Text("hudButton().querySelector('.entry-tip-key').textContent"));
        Assert.Equal("Repair all (2)", Label(page, "repairall"));
    }

    /// <summary>A panel opened before the Toolkit's script ran is drawn at once and gets its style and UI size when the Toolkit arrives.</summary>
    [Fact]
    public void A_panel_opened_before_the_Toolkit_loaded_gets_its_style_and_size_when_it_arrives()
    {
        var page = new PageScript(isToolkitFirst: false);

        page.Run(FakeUi);
        page.Open(YardView(Yard()));

        Assert.True(page.Is("document.getElementById('dm-root')"));
        Assert.False(page.Is("document.getElementById('dm-style')"));
        Assert.Equal("0", page.Text("handed.length"));

        page.LoadToolkit();

        Assert.True(page.Is("document.getElementById('dm-style').textContent.indexOf('#dm-root') >= 0"));
        Assert.Equal("1", page.Text("handed.length"));
        Assert.Equal("dm-root", page.Text("handed[0].el.id"));
    }

    /// <summary>The page draws in English until the plugin's words arrive, so its own copy must say the same as Texts.</summary>
    [Fact]
    public void The_pages_own_english_words_are_the_same_as_the_plugins()
    {
        var source = PageScript.Source;
        var block = source[source.IndexOf("var ENGLISH = {", StringComparison.Ordinal)..];
        block = block[..block.IndexOf("  };", StringComparison.Ordinal)];
        var english = System.Text.RegularExpressions.Regex.Matches(block, @"'?([\w.]+)'?: '((?:[^'\\]|\\.)*)'")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value.Replace("\\'", "'"));
        var counts = Texts.PageCounts.SelectMany(count => new[] { (Key: count.Key + ".one", count.Counted.One.En), (count.Key, count.Counted.Many.En) });

        Assert.Equal(Texts.Page.Select(word => (word.Key, word.Phrase.En)).Concat(counts).ToDictionary(word => word.Key, word => word.En), english);
    }

    [Fact]
    public void Typing_in_the_search_box_asks_for_the_keyboard_and_closing_gives_it_back()
    {
        var page = OpenYard();

        page.Click("panelButtonWith('tab', 'list')");
        page.Run("type(document.querySelector('.ex-find').querySelector('input'), 'coil')");

        Assert.Equal(new PageCommand[] { new PageCommand.Focus(true) }, page.Sent.Where(command => command is PageCommand.Focus));

        page.Run("window.__sldefense.close()");

        Assert.Equal(new PageCommand[] { new PageCommand.Focus(true), new PageCommand.Focus(false) }, page.Sent.Where(command => command is PageCommand.Focus));
    }
}
