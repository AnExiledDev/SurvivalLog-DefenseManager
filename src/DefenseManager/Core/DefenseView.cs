using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace DefenseManager.Core;

/// <summary>
/// The JSON the panel draws from: what the two top buttons would act on, the repair materials, and one row per
/// defense with its condition, its repair cost and whether each of its buttons would be taken. A button that would be
/// refused carries the reason as visible text, since the web view draws no hover tips. Ids are sent as strings because
/// a JavaScript number cannot hold every long. An electrical defense's row also carries its power: the switch as it
/// stands, its own setting and its type's, when there are power settings to show. Each row also says which square of the
/// yard grid it stands on, and the view carries the grid itself (each square by its game name too, which an Install
/// press names), the Settings tab's values and the defense packages the player could install.
/// </summary>
public static class DefenseView
{
    /// <summary>The view for a read: the defenses, an empty view saying why they could not be read, or null outside a game.</summary>
    public static string? Of(DefenseRead read, PowerPolicy? power = null, bool isChinese = false, PanelSettings? settings = null, TargetPolicy? targets = null) => read switch
    {
        DefenseRead.Ready ready => Build(ready.Survey, power, settings, targets),
        DefenseRead.NotReady notReady => Empty(NotReadyNote(notReady, isChinese), settings),
        DefenseRead.NoGame => null,
        _ => throw new InvalidOperationException("unknown defense read " + read),
    };

    public static string Build(Survey survey, PowerPolicy? power = null, PanelSettings? settings = null, TargetPolicy? targets = null)
    {
        var budget = MaterialBudget.Of(survey);
        var locked = LockedText(survey);
        var toRepair = survey.Defenses.Where(IsForRepairAll).ToList();
        var json = new StringBuilder(StartSize);

        return json.AppendHead(note: null, locked, toRepair.Count, survey.Defenses.Count(IsForClearAll))
            .Append(",\"materials\":[").AppendMaterials(survey, budget, toRepair)
            .Append("],\"defenses\":[").AppendRows(survey, budget, locked is null, power, targets)
            .Append("],\"yard\":").Append(YardJson(survey.Yard))
            .Append(",\"global\":").AppendPowerMode(power?.Global, survey.IsChinese)
            .Append(",\"globalTarget\":").AppendPriority(targets?.Global, survey.IsChinese)
            .Append(",\"settings\":").AppendSettings(settings)
            .Append(",\"packages\":[").AppendPackages(survey.Packages)
            .Append("],\"kinds\":[").AppendKinds(survey, settings?.AttackRate ?? 1)
            .Append("],\"supplies\":[").AppendSupplies(survey, budget)
            .Append("],\"reloadAll\":").AppendNumber(survey.IsHome ? survey.Defenses.Count(IsForReloadAll) : 0)
            .Append(',').AppendLayout(survey)
            .Append('}')
            .ToString();
    }

    /// <summary>The panel with no defenses and a note saying why, for when the game could not be read.</summary>
    public static string Empty(string note, PanelSettings? settings = null) =>
        new StringBuilder(1024).AppendHead(note, locked: null, repairAll: 0, clearAll: 0)
            .Append(",\"materials\":[],\"defenses\":[],\"yard\":null,\"global\":null,\"globalTarget\":null")
            .Append(",\"settings\":").AppendSettings(settings)
            .Append(",\"packages\":[],\"kinds\":[],\"supplies\":[],\"reloadAll\":0,").Append(NoLayout)
            .Append('}')
            .ToString();

    /// <summary>
    /// What the Layout bar draws from: the panel view's note, locked reason and two top-button counts, worked out the
    /// same way, so the bar and the panel never disagree. Only these go, so the bar is sent again only when one of them
    /// changes, not whenever a defense's condition does. Null outside a game.
    /// </summary>
    public static string? Bar(DefenseRead read, bool isChinese = false)
    {
        switch (read)
        {
            case DefenseRead.Ready ready:
                var defenses = ready.Survey.Defenses;
                var toRepair = 0;
                var toClear = 0;

                for (var i = 0; i < defenses.Count; i++)
                {
                    if (IsForRepairAll(defenses[i])) toRepair++;
                    if (IsForClearAll(defenses[i])) toClear++;
                }

                return new StringBuilder(256).AppendHead(note: null, LockedText(ready.Survey), toRepair, toClear).Append('}').ToString();
            case DefenseRead.NotReady notReady:
                return new StringBuilder(256).AppendHead(NotReadyNote(notReady, isChinese), locked: null, repairAll: 0, clearAll: 0).Append('}').ToString();
            case DefenseRead.NoGame:
                return null;
            default:
                throw new InvalidOperationException("unknown defense read " + read);
        }
    }

    private static string NotReadyNote(DefenseRead.NotReady notReady, bool isChinese) =>
        OutcomeMessage.Describe(new DefenseOutcome.NotReady(notReady.Reason), isChinese) ?? notReady.Reason;

    /// <summary>Damaged and not queued for anything: what Repair all takes on.</summary>
    private static bool IsForRepairAll(Defense defense) => defense.IsDamaged && !defense.IsRepairQueued && !defense.IsRemovalQueued && !defense.IsUpgradeQueued;

    /// <summary>What Reload all counts: room in it, and nothing lined up that fills it, upgrades it or takes it down.</summary>
    private static bool IsForReloadAll(Defense defense) => defense is { Supply: { IsFull: false, IsReloadQueued: false }, IsRemovalQueued: false, IsUpgradeQueued: false };

    /// <summary>Broken and allowed to come down: what Clear all broken takes on.</summary>
    private static bool IsForClearAll(Defense defense) => defense.IsBroken && RemoveCheck.Judge(defense) is RemoveVerdict.Allowed;

    private static string? LockedText(Survey survey)
    {
        if (survey.IsWaveLocked) return Texts.WaveLocked.Pick(survey.IsChinese);
        if (!survey.IsHome) return Texts.AwayFromHome.Pick(survey.IsChinese);

        return null;
    }

    /// <summary>
    /// Room for the parts every view has. The rows grow the builder from there in small blocks, which the collector
    /// clears more cheaply than one block sized for every row.
    /// </summary>
    private const int StartSize = 16 * 1024;

    /// <summary>The start of the panel view and the whole of the bar's, so the two always agree.</summary>
    private static StringBuilder AppendHead(this StringBuilder json, string? note, string? locked, int repairAll, int clearAll) =>
        json.Append("{\"note\":").AppendText(note)
            .Append(",\"locked\":").AppendText(locked)
            .Append(",\"repairAll\":").AppendNumber(repairAll)
            .Append(",\"clearAll\":").AppendNumber(clearAll);

    private const string NoLayout = "\"points\":null,\"buy\":{},\"plans\":[]";

    private static StringBuilder AppendMaterials(this StringBuilder json, Survey survey, MaterialBudget budget, List<Defense> toRepair)
    {
        var count = 0;

        foreach (var (itemId, material) in survey.Materials.OrderBy(entry => entry.Key))
        {
            if (count++ > 0) json.Append(',');

            json.Append("{\"name\":").AppendText(material.Name)
                .Append(",\"icon\":").AppendText(material.Icon)
                .Append(",\"free\":").AppendNumber(budget.Left(itemId))
                .Append(",\"need\":").AppendNumber(NeededBy(toRepair, itemId))
                .Append('}');
        }

        return json;
    }

    private static StringBuilder AppendRows(this StringBuilder json, Survey survey, MaterialBudget budget, bool isUnlocked, PowerPolicy? power, TargetPolicy? targets)
    {
        var count = 0;

        foreach (var defense in survey.Defenses.OrderBy(defense => defense.Name, StringComparer.Ordinal).ThenBy(defense => defense.Id))
        {
            if (count++ > 0) json.Append(',');

            json.AppendRow(defense, survey, budget, isUnlocked, power, targets);
        }

        return json;
    }

    /// <summary>
    /// One defense, judged on its own against the character's stamina and the materials left after repairs already queued: the row says whether
    /// this one repair would be taken now, not whether it fits in a Repair all round.
    /// </summary>
    private static StringBuilder AppendRow(this StringBuilder json, Defense defense, Survey survey, MaterialBudget budget, bool isUnlocked, PowerPolicy? power, TargetPolicy? targets)
    {
        var repair = RepairCheck.Judge(defense, budget, survey);
        var remove = RemoveCheck.Judge(defense);
        var upgrade = UpgradeCheck.Judge(defense, budget, survey);
        var place = survey.Yard is { } yard && yard.AnchorOf(defense) is { } anchor ? yard.PlaceOf(anchor) : (GridPlace?)null;

        return json.Append("{\"id\":\"").AppendNumber(defense.Id).Append("\",\"type\":").AppendNumber(defense.ConfigId)
            .Append(",\"name\":").AppendText(defense.Name).Append(",\"icon\":").AppendText(defense.Icon)
            .Append(",\"row\":").AppendNumberOrNull(place?.Row).Append(",\"col\":").AppendNumberOrNull(place?.Column)
            .Append(",\"more\":[").AppendMore(defense, survey.Yard)
            .Append("],\"cur\":").AppendNumber(defense.Current).Append(",\"max\":").AppendNumber(defense.Max)
            .Append(",\"state\":").AppendText(State(defense)).Append(",\"queued\":").AppendText(Queued(defense))
            .Append(",\"cost\":[").AppendCost(defense.Cost, survey, budget)
            .Append("],\"canRepair\":").AppendFlag(isUnlocked && repair is RepairVerdict.Allowed)
            .Append(",\"why\":").AppendText(OutcomeMessage.WhyNot(repair, survey.IsChinese))
            .Append(",\"canRemove\":").AppendFlag(isUnlocked && remove is RemoveVerdict.Allowed)
            .Append(",\"removeWhy\":").AppendText(OutcomeMessage.WhyNotRemove(remove, survey.IsChinese))
            .Append(",\"supply\":").AppendSupply(defense, survey, budget)
            .Append(",\"up\":[").AppendCost(upgrade is UpgradeVerdict.TopLevel ? NoCost : UpgradeCheck.CostOf(defense, survey.KindOf(defense)), survey, budget)
            .Append("],\"canUpgrade\":").AppendFlag(isUnlocked && upgrade is UpgradeVerdict.Allowed)
            .Append(",\"upgradeWhy\":").AppendText(OutcomeMessage.WhyNotUpgrade(upgrade, survey.IsChinese))
            .Append(",\"power\":").AppendPower(defense, power, survey.IsChinese)
            .Append(",\"target\":").AppendTarget(defense, survey, targets)
            .Append('}');
    }

    /// <summary>
    /// The other squares a defense covers past the one it was placed on, each as "row:column", the way the page keys its
    /// squares. Nothing for a defense on one square.
    /// </summary>
    private static StringBuilder AppendMore(this StringBuilder json, Defense defense, Yard? yard)
    {
        if (yard is null || defense.Squares is not { Count: > 1 }) return json;

        var squares = yard.SquaresOf(defense);

        for (var i = 1; i < squares.Count; i++)
        {
            var place = yard.PlaceOf(squares[i]);

            if (i > 1) json.Append(',');

            json.Append('"').AppendNumber(place.Row).Append(':').AppendNumber(place.Column).Append('"');
        }

        return json;
    }

    private static readonly IReadOnlyDictionary<int, int> NoCost = new Dictionary<int, int>();

    /// <summary>
    /// Null for a defense that takes no ammo or fuel. A reload is offered during waves too, as the game does, so only
    /// being away turns it off.
    /// </summary>
    private static StringBuilder AppendSupply(this StringBuilder json, Defense defense, Survey survey, MaterialBudget budget)
    {
        if (defense.Supply is not { } supply) return json.Append("null");

        var verdict = ReloadCheck.Judge(defense, survey, budget.Left);

        return json.Append("{\"name\":").AppendText(survey.MaterialName(supply.ItemId))
            .Append(",\"icon\":").AppendText(survey.ItemOf(supply.ItemId)?.Icon)
            .Append(",\"left\":").AppendNumber(supply.Left).Append(",\"max\":").AppendNumber(supply.Max)
            .Append(",\"low\":").AppendFlag(supply.IsLow).Append(",\"full\":").AppendFlag(supply.IsFull)
            .Append(",\"queued\":").AppendFlag(supply.IsReloadQueued)
            .Append(",\"can\":").AppendFlag(survey.IsHome && verdict is ReloadVerdict.Allowed)
            .Append(",\"why\":").AppendText(OutcomeMessage.WhyNotReload(verdict, survey.IsChinese))
            .Append('}');
    }

    /// <summary>The ammo and fuel the defenses here take: how much the home has free, and how much would fill them all.</summary>
    private static StringBuilder AppendSupplies(this StringBuilder json, Survey survey, MaterialBudget budget)
    {
        var count = 0;
        var waiting = survey.Defenses.Where(defense => defense.Supply is not null).GroupBy(defense => defense.Supply!.ItemId).OrderBy(group => group.Key);

        foreach (var group in waiting)
        {
            if (count++ > 0) json.Append(',');

            json.Append("{\"name\":").AppendText(survey.MaterialName(group.Key))
                .Append(",\"icon\":").AppendText(survey.ItemOf(group.Key)?.Icon)
                .Append(",\"free\":").AppendNumber(budget.Left(group.Key))
                .Append(",\"need\":").AppendNumber(group.Where(IsForReloadAll).Sum(defense => defense.Supply!.Needed))
                .Append('}');
        }

        return json;
    }

    /// <summary>What each type here does and upgrades to. The attack rate setting is worked into the time between hits, because the game's table does not have it.</summary>
    private static StringBuilder AppendKinds(this StringBuilder json, Survey survey, double attackRate)
    {
        var count = 0;

        foreach (var kind in (survey.Kinds ?? NoKinds).Values.OrderBy(kind => kind.ConfigId))
        {
            if (count++ > 0) json.Append(',');

            json.Append("{\"type\":").AppendNumber(kind.ConfigId).Append(",\"tier\":").AppendNumber(kind.Tier)
                .Append(",\"stats\":[").AppendStats(kind.Stats, attackRate).Append("],\"next\":");

            if (kind.Next is { } next)
            {
                json.Append("{\"name\":").AppendText(next.Name).Append(",\"icon\":").AppendText(next.Icon)
                    .Append(",\"stats\":[").AppendStats(next.Stats, attackRate).Append("]}");
            }
            else
            {
                json.Append("null");
            }

            json.Append('}');
        }

        return json;
    }

    private static readonly IReadOnlyDictionary<int, DefenseKind> NoKinds = new Dictionary<int, DefenseKind>();

    private static StringBuilder AppendStats(this StringBuilder json, IReadOnlyList<Stat> stats, double attackRate)
    {
        for (var i = 0; i < stats.Count; i++)
        {
            var (key, value) = stats[i];

            if (i > 0) json.Append(',');

            json.Append("{\"key\":").AppendText(key).Append(",\"value\":").Append(Dec(key == "every" && attackRate > 0 ? value / attackRate : value)).Append('}');
        }

        return json;
    }

    /// <summary>Each item a job takes, by item id, with how many of it the materials left fall short.</summary>
    private static StringBuilder AppendCost(this StringBuilder json, IReadOnlyDictionary<int, int> cost, Survey survey, MaterialBudget budget)
    {
        if (cost.Count == 0) return json;

        var itemIds = cost.Keys.ToArray();

        Array.Sort(itemIds);

        for (var i = 0; i < itemIds.Length; i++)
        {
            var itemId = itemIds[i];
            var count = cost[itemId];
            var icon = survey.ItemOf(itemId)?.Icon;

            if (i > 0) json.Append(',');

            json.Append("{\"name\":").AppendText(survey.MaterialName(itemId))
                .Append(",\"icon\":").AppendText(icon)
                .Append(",\"count\":").AppendNumber(count)
                .Append(",\"short\":").AppendNumber(Math.Max(0, count - budget.Left(itemId)))
                .Append('}');
        }

        return json;
    }

    /// <summary>
    /// Null for a defense with no power switch, or with no power settings to show (while they cannot be read). "mode" is
    /// the mode it runs in; "own" and "typeOwn" are the defense's and its type's own settings (a config name, or null
    /// for none) and "typeMode" the mode its type runs in. "managed" is false while the mod leaves the defense alone
    /// because it is broken or not working.
    /// </summary>
    private static StringBuilder AppendPower(this StringBuilder json, Defense defense, PowerPolicy? power, bool isChinese)
    {
        if (defense.Power is not { } state || power is null) return json.Append("null");

        var key = DefenseKey.Of(defense.ConfigId, defense.Position);

        return json.Append("{\"on\":").AppendFlag(state.IsOn)
            .Append(",\"managed\":").AppendFlag(defense.IsPowerManaged)
            .Append(",\"mode\":").AppendText(PowerModes.Label(power.ModeOf(key), isChinese))
            .Append(",\"own\":").AppendText(ConfigName(power.OwnSetting(key)))
            .Append(",\"typeOwn\":").AppendText(ConfigName(power.Settings.TypeSetting(defense.ConfigId)))
            .Append(",\"typeMode\":").AppendPowerMode(power.TypeMode(defense.ConfigId), isChinese)
            .Append('}');
    }

    /// <summary>
    /// Null for a defense with no choice of who to attack, or with no target settings to show (while they cannot be
    /// read). "own", "typeOwn" and "typeMode" are as in the power part.
    /// </summary>
    private static StringBuilder AppendTarget(this StringBuilder json, Defense defense, Survey survey, TargetPolicy? targets)
    {
        if (targets is null || survey.KindOf(defense) is not { PicksTargets: true }) return json.Append("null");

        var key = DefenseKey.Of(defense.ConfigId, defense.Position);

        return json.Append("{\"own\":").AppendText(ConfigName(targets.OwnSetting(key)))
            .Append(",\"typeOwn\":").AppendText(ConfigName(targets.Settings.TypeSetting(defense.ConfigId)))
            .Append(",\"typeMode\":").AppendPriority(targets.TypeMode(defense.ConfigId), survey.IsChinese)
            .Append('}');
    }

    private static string? ConfigName(TargetPriority? priority) => priority is { } set ? TargetPriorities.ConfigName(set) : null;

    /// <summary>A target choice as its config name and its label, or null.</summary>
    private static StringBuilder AppendPriority(this StringBuilder json, TargetPriority? priority, bool isChinese) => priority is { } set
        ? json.Append("{\"name\":").AppendText(TargetPriorities.ConfigName(set)).Append(",\"label\":").AppendText(TargetPriorities.Label(set, isChinese)).Append('}')
        : json.Append("null");

    private static string? ConfigName(PowerMode? mode) => mode is { } set ? PowerModes.ConfigName(set) : null;

    /// <summary>A mode as its config name and its label, or null.</summary>
    private static StringBuilder AppendPowerMode(this StringBuilder json, PowerMode? mode, bool isChinese) => mode is { } set
        ? json.Append("{\"name\":").AppendText(PowerModes.ConfigName(set)).Append(",\"label\":").AppendText(PowerModes.Label(set, isChinese)).Append('}')
        : json.Append("null");

    /// <summary>A packed defense the Install list offers: how many lie in the yard and how many wait in Package Bank.</summary>
    private static StringBuilder AppendPackages(this StringBuilder json, IReadOnlyList<DefensePackage>? packages)
    {
        var count = 0;

        foreach (var package in (packages ?? Array.Empty<DefensePackage>()).Where(package => package.Count > 0).OrderBy(package => package.Name, StringComparer.Ordinal))
        {
            if (count++ > 0) json.Append(',');

            json.Append("{\"type\":").AppendNumber(package.ConfigId)
                .Append(",\"name\":").AppendText(package.Name)
                .Append(",\"icon\":").AppendText(package.Icon)
                .Append(",\"yard\":").AppendNumber(package.YardBags.Count)
                .Append(",\"bank\":").AppendNumber(package.Banked)
                .Append('}');
        }

        return json;
    }

    /// <summary>
    /// What buying and moving from the panel draws from: the player's Survival Points (null when unreadable), why each
    /// square that is not the player's can't be bought, and the plans in the game's plan queue.
    /// </summary>
    private static StringBuilder AppendLayout(this StringBuilder json, Survey survey) =>
        json.Append("\"points\":").AppendNumberOrNull(survey.SurvivalPoints)
            .Append(",\"buy\":{").AppendBuy(survey)
            .Append("},\"plans\":[").AppendPlans(survey.Plans, survey.Yard)
            .Append(']');

    /// <summary>Why each square that is not the player's can't be bought, by its game name; null when it can.</summary>
    private static StringBuilder AppendBuy(this StringBuilder json, Survey survey)
    {
        var count = 0;

        foreach (var square in survey.Yard?.Squares ?? Array.Empty<YardSquare>())
        {
            if (square.IsOwned) continue;
            if (count++ > 0) json.Append(',');

            json.AppendText(square.Name).Append(':').AppendText(OutcomeMessage.WhyNotBuy(BuyCheck.Judge(survey, square), survey.IsChinese));
        }

        return json;
    }

    /// <summary>Each plan with the grid square it is headed for. Ids are strings, as in the rows.</summary>
    private static StringBuilder AppendPlans(this StringBuilder json, IReadOnlyList<QueuedPlan>? plans, Yard? yard)
    {
        for (var i = 0; plans != null && i < plans.Count; i++)
        {
            var plan = plans[i];
            var place = yard?.Squares.FirstOrDefault(candidate => candidate.Name == plan.Square) is { } square ? yard.PlaceOf(square) : (GridPlace?)null;

            if (i > 0) json.Append(',');

            json.Append("{\"kind\":").AppendText(plan.Kind == PlanKind.Move ? "move" : "install")
                .Append(",\"id\":\"").AppendNumber(plan.Id).Append('"')
                .Append(",\"square\":").AppendText(plan.Square)
                .Append(",\"r\":").AppendNumberOrNull(place?.Row).Append(",\"c\":").AppendNumberOrNull(place?.Column)
                .Append(",\"name\":").AppendText(plan.Name)
                .Append(",\"icon\":").AppendText(plan.Icon)
                .Append('}');
        }

        return json;
    }

    /// <summary>
    /// The grid's size, every square by row and column with whether it is the player's and its price, and the door and
    /// window along the house wall by column (with a fraction, as they stand between square centres). Null without a grid.
    /// The game side hands back the same grid until a square changes hands, so the text for the last grid is kept.
    /// </summary>
    private static string YardJson(Yard? yard)
    {
        if (yard is null || yard.Squares.Count == 0) return "null";

        // Read and replaced as one reference, so views built on two threads at once (as tests are) never mix grids.
        if (_yardText is { } kept && ReferenceEquals(kept.Yard, yard)) return kept.Json;

        var json = BuildYardJson(yard);

        _yardText = new YardText(yard, json);

        return json;
    }

    private sealed record YardText(Yard Yard, string Json);

    private static YardText? _yardText;

    private static string BuildYardJson(Yard yard)
    {
        var json = new StringBuilder(64 * yard.Squares.Count);

        json.Append("{\"cols\":").AppendNumber(yard.Columns)
            .Append(",\"rows\":").AppendNumber(yard.Rows)
            .Append(",\"straight\":").AppendFlag(yard.HasStraightRows)
            .Append(",\"squares\":[");

        for (var i = 0; i < yard.Squares.Count; i++)
        {
            var square = yard.Squares[i];
            var place = yard.PlaceOf(square);

            if (i > 0) json.Append(',');

            json.Append("{\"n\":").AppendText(square.Name)
                .Append(",\"r\":").AppendNumber(place.Row)
                .Append(",\"c\":").AppendNumber(place.Column)
                .Append(",\"own\":").AppendFlag(square.IsOwned)
                .Append(",\"price\":").AppendNumber(square.Price)
                .Append('}');
        }

        json.Append("],\"wall\":[");

        for (var i = 0; i < yard.Wall.Count; i++)
        {
            var feature = yard.Wall[i];

            if (i > 0) json.Append(',');

            json.Append("{\"kind\":").AppendText(feature.Kind == WallFeatureKind.Door ? "door" : "window")
                .Append(",\"at\":").Append(Dec(yard.ColumnAt(feature.X)))
                .Append('}');
        }

        return json.Append("]}").ToString();
    }

    private static StringBuilder AppendSettings(this StringBuilder json, PanelSettings? settings) => settings is null
        ? json.Append("null")
        : json.Append("{\"key\":").AppendText(settings.Key)
            .Append(",\"layout\":").AppendFlag(settings.LayoutControls)
            .Append(",\"mode\":").AppendText(PowerModes.ConfigName(settings.DefaultMode))
            .Append(",\"target\":").AppendText(TargetPriorities.ConfigName(settings.DefaultTarget))
            .Append(",\"range\":").Append(Dec(settings.ProximityRange))
            .Append(",\"crawler\":").Append(Dec(settings.CrawlerDodge))
            .Append(",\"armored\":").Append(Dec(settings.ArmoredCrawlerDodge))
            .Append(",\"rate\":").Append(Dec(settings.AttackRate))
            .Append(",\"waves\":").AppendFlag(settings.AllowDuringWaves)
            .Append(",\"doors\":").AppendFlag(settings.DoorUnlocks)
            .Append(",\"windows\":").AppendFlag(settings.WindowUnlocks)
            .Append(",\"forts\":").AppendFlag(settings.FortificationUnlocks)
            .Append(",\"actions\":").AppendFlag(settings.LayoutActions)
            .Append('}');

    private static string Dec(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    private static int NeededBy(IEnumerable<Defense> defenses, int itemId) => defenses.Sum(defense => defense.Cost.GetValueOrDefault(itemId));

    private static string State(Defense defense)
    {
        if (defense.IsBroken) return "broken";

        return defense.IsDamaged ? "damaged" : "intact";
    }

    /// <summary>A removal outranks the rest: the defense is coming down either way.</summary>
    private static string? Queued(Defense defense)
    {
        if (defense.IsRemovalQueued) return "remove";

        if (defense.IsUpgradeQueued) return "upgrade";

        return defense.IsRepairQueued ? "repair" : null;
    }
}
