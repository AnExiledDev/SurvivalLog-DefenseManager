using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace DefenseManager.Core;

/// <summary>The words the mod puts on screen: press results, refusal reasons, power settings and the panel's own labels.</summary>
public static class Texts
{
    private const string Log = "BepInEx/defense-manager.log";

    // Press results and the reasons beside a disabled button.
    public static readonly Phrase NotReady = new("Can't manage defenses right now: {0}.", "现在无法管理防御设施：{0}。");
    public static readonly Phrase WaveLocked = new("A zombie wave is on, so defenses can't be repaired or removed until it ends. Turn on Work during waves in Settings to change that.", "尸潮正在进行，结束前无法修理或拆除防御设施。在设置中开启「尸潮期间操作」即可。");
    public static readonly Phrase AwayFromHome = new("Go home first: your defenses are there.", "请先回家：你的防御设施在那里。");
    public static readonly Phrase InLayout = new("Work starts when you leave Layout.", "离开「规划模式」后开始工作。");
    public static readonly Phrase QueueBusy = new("Finish or cancel your queued actions first.", "请先完成或取消已排队的行动。");
    public static readonly Phrase AllRepaired = new("Every defense is fully repaired.", "所有防御设施都不需要修理。");
    public static readonly Phrase NoneBroken = new("No broken defenses.", "没有损毁的防御设施。");
    public static readonly Phrase Gone = new("That defense is gone.", "这个防御设施已经不在了。");

    /// <summary>{0} is the job ("repair", "removal"), {1} the defense.</summary>
    public static readonly Phrase NotQueuedRepair = new("The game would not queue the repair of {0}.", "游戏没有把{0}加入修理队列。");
    public static readonly Phrase NotQueuedRemoval = new("The game would not queue the removal of {0}.", "游戏没有把{0}加入拆除队列。");

    /// <summary>{0} is the job, already in the plural when there were several.</summary>
    public static readonly Counted StartRepairFailed = new(new("Could not start the repair, see " + Log + ".", "无法开始修理，详见 " + Log + "。"), new("Could not start the repairs, see " + Log + ".", "无法开始修理工作，详见 " + Log + "。"));
    public static readonly Counted StartRemovalFailed = new(new("Could not start the removal, see " + Log + ".", "无法开始拆除，详见 " + Log + "。"), new("Could not start the removals, see " + Log + ".", "无法开始拆除工作，详见 " + Log + "。"));

    public static readonly Phrase QueuedRepair = new("Repairing {0}.", "正在修理{0}。");
    public static readonly Phrase QueuedRemoval = new("Removing {0}.", "正在拆除{0}。");
    public static readonly Phrase QueuedReload = new("Reloading {0}.", "正在装填{0}。");
    public static readonly Phrase QueuedUpgrade = new("Upgrading {0}.", "正在升级{0}。");
    public static readonly Phrase NotQueuedReload = new("The game would not queue the reload of {0}.", "游戏没有把{0}加入装填队列。");
    public static readonly Phrase NotQueuedUpgrade = new("The game would not queue the upgrade of {0}.", "游戏没有把{0}加入升级队列。");
    public static readonly Phrase StartReloadFailed = new("Could not start reloading, see " + Log + ".", "无法开始装填，详见 " + Log + "。");
    public static readonly Phrase StartUpgradeFailed = new("Could not start the upgrade, see " + Log + ".", "无法开始升级，详见 " + Log + "。");
    public static readonly Phrase AllLoaded = new("Every defense is full.", "所有防御设施都已装满。");
    public static readonly Phrase AlreadyQueuedReload = new("{0} is already queued for a reload.", "{0}已在装填队列中。");
    public static readonly Phrase AlreadyQueuedUpgrade = new("{0} is already queued for an upgrade.", "{0}已在升级队列中。");
    public static readonly Phrase IsFull = new("{0} is full.", "{0}已装满。");
    public static readonly Phrase TakesNoSupply = new("{0} needs no ammo or fuel.", "{0}不需要弹药或燃料。");
    public static readonly Phrase TopLevel = new("{0} can't be upgraded.", "{0}无法升级。");
    public static readonly Phrase CantReloadWhy = new("Can't reload {0}: {1}.", "无法装填{0}：{1}。");
    public static readonly Phrase CantReload = new("Can't reload {0}.", "无法装填{0}。");
    public static readonly Phrase CantUpgradeWhy = new("Can't upgrade {0}: {1}.", "无法升级{0}：{1}。");
    public static readonly Phrase CantUpgrade = new("Can't upgrade {0}.", "无法升级{0}。");
    public static readonly Phrase NoneLeft = new("You have no {0}", "你没有{0}");
    public static readonly Phrase NoItemsLeft = new("You have run out of {0}.", "{0}已用完。");
    public static readonly Phrase NothingReloaded = new("Nothing was reloaded.", "没有装填任何防御设施。");
    public static readonly Phrase BlockedBecause = new("The game refused some: {0}.", "游戏拒绝了一部分：{0}。");
    public static readonly Phrase TooTired = new("Not enough stamina (needs {0})", "精力不足（需要 {0}）");
    public static readonly Counted Reloading = new(new("Reloading {0} defense.", "正在装填 {0} 个防御设施。"), new("Reloading {0} defenses.", "正在装填 {0} 个防御设施。"));
    public static readonly Counted AlreadyReloading = new(new("Already reloading: {0} reload still queued.", "已在装填：还有 {0} 项装填在排队。"), new("Already reloading: {0} reloads still queued.", "已在装填：还有 {0} 项装填在排队。"));
    public static readonly Phrase UpgradeQueuedFirst = new("Upgrade queued: let it finish or cancel it first", "已排队升级：请等它完成或先取消");
    public static readonly Phrase SquareTaken = new("That square is not free any more.", "这个格子已经不是空格了。");
    public static readonly Phrase NoPackage = new("No package of that defense in the yard or in Package Bank.", "院子里和 Package Bank 中都没有这个防御设施的包裹。");
    public static readonly Phrase InstallBusy = new("Already installing something: let it finish first.", "正在安装别的东西：请等它完成。");
    public static readonly Phrase NoFreeSpot = new("{0} is in Package Bank, but every yard package spot is full.", "{0}在 Package Bank 中，但院子里的包裹位都满了。");
    public static readonly Phrase BankFailed = new("Package Bank would not give {0} back, see " + Log + ".", "Package Bank 没能取出{0}，详见 " + Log + "。");
    public static readonly Phrase NotInstalled = new("The game would not install {0} there.", "游戏无法在这里安装{0}。");
    public static readonly Phrase Installing = new("Installing {0}.", "正在安装{0}。");
    public static readonly Phrase TakenOutOfBank = new("Took it out of Package Bank and put it in the yard.", "已从 Package Bank 取出，放到了院子里。");
    public static readonly Phrase ActionsOff = new("Turn on \"Buy and move from the panel\" in Settings first.", "请先在设置中开启「在面板中购买和移动」。");
    public static readonly Phrase AlreadyYours = new("That square is already yours.", "这个格子已经属于你了。");

    /// <summary>{0} is the reason, one of the Buy reasons below.</summary>
    public static readonly Phrase CantBuy = new("Can't buy that square. {0}.", "无法购买这个格子。{0}。");

    public static readonly Counted Bought = new(new("Square bought for {0} Survival Point.", "已花费 {0} 生存点购买这个格子。"), new("Square bought for {0} Survival Points.", "已花费 {0} 生存点购买这个格子。"));
    public static readonly Phrase NotBought = new("The game would not sell that square.", "游戏没有卖出这个格子。");
    public static readonly Phrase NotOwned = new("That square is not yours yet.", "这个格子还不属于你。");
    public static readonly Phrase SameSquare = new("{0} is already on that square.", "{0}已经在这个格子上了。");
    public static readonly Phrase MoveQueued = new("{0} has a move planned already. Cancel it in the Planned list first.", "{0}已经计划了移动。请先在「计划」列表中取消。");
    public static readonly Phrase NotMoved = new("The game would not move {0} there.", "游戏无法把{0}移动到这里。");
    public static readonly Phrase Moving = new("Moving {0}.", "正在移动{0}。");
    public static readonly Phrase PlanGone = new("That plan is not queued any more.", "这个计划已经不在队列中了。");
    public static readonly Phrase NotCancelled = new("Could not cancel the plan for {0}, see " + Log + ".", "无法取消{0}的计划，详见 " + Log + "。");
    public static readonly Phrase Cancelled = new("Cancelled the plan for {0}.", "已取消{0}的计划。");

    // Why a square's Buy button is off.
    public static readonly Phrase BuyWaveLocked = new("Squares can't be bought during a zombie wave", "尸潮期间无法购买格子");
    public static readonly Phrase PointsUnreadable = new("Your Survival Points or Defense level could not be read", "无法读取你的生存点或防御等级");
    public static readonly Phrase BuyHidden = new("It doesn't show on the Layout screen yet. It unlocks at Defense level {0}", "「规划模式」中还不显示，防御等级达到 {0} 级后解锁");
    public static readonly Phrase BuyNeedsLevel = new("Unlocks at Defense level {0}", "防御等级达到 {0} 级后解锁");
    public static readonly Phrase BuyNotNextToOwned = new("It has to be next to a square you own", "需与你已拥有的格子相邻");
    public static readonly Phrase BuyShort = new("Not enough Survival Points, you have {0}", "生存点不足，你有 {0} 点");

    public static readonly Phrase NothingRepaired = new("Nothing repaired.", "没有修理任何防御设施。");
    public static readonly Counted AlreadyRepairing = new(new("Already repairing: {0} repair still queued.", "已在修理：还有 {0} 项修理在排队。"), new("Already repairing: {0} repairs still queued.", "已在修理：还有 {0} 项修理在排队。"));
    public static readonly Counted Repairing = new(new("Repairing {0} defense.", "正在修理 {0} 个防御设施。"), new("Repairing {0} defenses.", "正在修理 {0} 个防御设施。"));

    /// <summary>{1} is how many were already queued.</summary>
    public static readonly Counted RepairingMore = new(new("Repairing {0} defense, {1} more already queued.", "正在修理 {0} 个防御设施，另有 {1} 个已在队列中。"), new("Repairing {0} defenses, {1} more already queued.", "正在修理 {0} 个防御设施，另有 {1} 个已在队列中。"));

    public static readonly Phrase NothingCleared = new("Nothing cleared.", "没有清除任何防御设施。");
    public static readonly Counted AlreadyClearing = new(new("Already clearing: {0} removal still queued.", "已在清除：还有 {0} 项拆除在排队。"), new("Already clearing: {0} removals still queued.", "已在清除：还有 {0} 项拆除在排队。"));
    public static readonly Counted Removing = new(new("Removing {0} broken defense.", "正在拆除 {0} 个损毁的防御设施。"), new("Removing {0} broken defenses.", "正在拆除 {0} 个损毁的防御设施。"));
    public static readonly Counted RemovingMore = new(new("Removing {0} broken defense, {1} more already queued.", "正在拆除 {0} 个损毁的防御设施，另有 {1} 个已在队列中。"), new("Removing {0} broken defenses, {1} more already queued.", "正在拆除 {0} 个损毁的防御设施，另有 {1} 个已在队列中。"));
    public static readonly Phrase BeingRemoved = new("Skipped {0} already queued for removal.", "{0} 个已排队拆除，因此未修理。");
    public static readonly Phrase BeingRepaired = new("Kept {0} already queued for repair.", "{0} 个已排队修理，因此保留。");
    public static readonly Phrase BeingUpgraded = new("Kept {0} already queued for an upgrade.", "{0} 个已排队升级，因此保留。");
    public static readonly Phrase RefusedByQueue = new("The game's queue refused {0}.", "{0} 个被游戏的队列拒绝。");

    /// <summary>{0} is how many, {1} the named list.</summary>
    public static readonly Phrase ShortOfMaterials = new("Not enough materials for {0} more: {1}.", "{0} 个因材料不足未修理：{1}。");

    public static readonly Phrase ShortfallNamed = new("{0} needs {1}", "{0}还差{1}");
    public static readonly Phrase AndMore = new("and {0} more", "另有 {0} 个");
    public static readonly Phrase CantRepairCount = new("{0} can't be repaired right now.", "{0} 个现在无法修理。");
    public static readonly Phrase CantRepairCountWhy = new("{0} can't be repaired right now: {1}.", "{0} 个现在无法修理：{1}。");
    public static readonly Phrase AlreadyQueuedRepair = new("{0} is already queued for repair.", "{0}已在修理队列中。");
    public static readonly Phrase QueuedForRemoval = new("{0} is queued for removal.", "{0}已排队等待拆除。");
    public static readonly Phrase NeedsNoRepair = new("{0} needs no repair.", "{0}不需要修理。");
    public static readonly Phrase CantRepairWhy = new("Can't repair {0}: {1}.", "无法修理{0}：{1}。");
    public static readonly Phrase CantRepair = new("Can't repair {0} right now.", "现在无法修理{0}。");
    public static readonly Phrase CantRepairShort = new("Can't repair {0}: needs {1}.", "无法修理{0}：还差{1}。");
    public static readonly Phrase AlreadyQueuedRemoval = new("{0} is already queued for removal.", "{0}已在拆除队列中。");
    public static readonly Phrase QueuedForRepair = new("{0} is queued for repair: let it finish or cancel it first.", "{0}已排队修理：请等它完成或先取消。");
    public static readonly Phrase NotAllowed = new("The game would not allow it", "游戏不允许");
    public static readonly Phrase Needs = new("Needs {0}", "还差{0}");
    public static readonly Phrase RepairQueuedFirst = new("Repair queued: let it finish or cancel it first", "已排队修理：请等它完成或先取消");

    /// <summary>One missing material: {0} is how many, {1} its name.</summary>
    public static readonly Phrase NeedItem = new("{0} more {1}", "{0} 个{1}");

    public static readonly Phrase OutOfStamina = new("Not enough stamina to start a repair (needs {0})", "精力不足，无法开始修理（需要 {0}）");

    /// <summary>A material the game did not name; {0} is its id.</summary>
    public static readonly Phrase UnnamedItem = new("Item {0}", "物品 {0}");

    // Why the game could not be read, or why one defense cannot be repaired.
    public static readonly Phrase NoWorld = new("the game world is not loaded", "游戏世界尚未载入");
    public static readonly Phrase ReadFailed = new("the game could not be read, see " + Log, "无法读取游戏，详见 " + Log);
    public static readonly Phrase NoRepair = new("it has no repair", "它无法修理");
    public static readonly Phrase CostUnreadable = new("its repair cost could not be read", "无法读取它的修理费用");
    public static readonly Phrase CheckFailed = new("the game's repair check failed, see " + Log, "游戏的修理检查出错，详见 " + Log);

    /// <summary>Who a toast is from, on its first line.</summary>
    public static readonly Phrase Source = new("Defense Manager", "防御管理");

    public static readonly Phrase Failed = new("Defense Manager failed, see " + Log + ".", "Defense Manager 出错，详见 " + Log + "。");

    // Power and target settings.
    public static readonly Phrase NoSave = new("These settings are kept per save, and this game has no save yet. Save the game first.", "这些设置按存档保存，而这局游戏还没有存档。请先保存游戏。");
    public static readonly Phrase Unreadable = new("The settings file could not be read, so nothing was changed. See " + Log + ".", "无法读取设置文件，因此没有做任何更改。详见 " + Log + "。");
    public static readonly Phrase NoGame = new("Load a game first.", "请先载入游戏。");
    public static readonly Phrase NoSwitch = new("That defense has no power switch.", "这个防御设施没有电源开关。");
    public static readonly Phrase NoTargets = new("You can't choose targets for that defense.", "这个防御设施不能选择攻击目标。");
    public static readonly Phrase NotSaved = new("The setting couldn't be saved to the file, so it only lasts until you close the game.", "设置无法写入文件，关闭游戏后就会失效。");

    /// <summary>{0} is the defense, {1} the mode or who it attacks first.</summary>
    public static readonly Phrase DefenseSet = new("{0} set to {1}.", "{0}已设为{1}。");

    public static readonly Phrase DefenseFollowsType = new("{0} now follows its type setting ({1}).", "{0}现在跟随类型设置（{1}）。");
    public static readonly Phrase TypeSet = new("Every {0} set to {1}.", "所有{0}已设为{1}。");
    public static readonly Phrase TypeFollowsGlobal = new("Every {0} now follows the global setting ({1}).", "所有{0}现在跟随全局设置（{1}）。");
    public static readonly Phrase AlwaysOn = new("Always on", "常开");
    public static readonly Phrase WaveOnly = new("Wave only", "仅尸潮");
    public static readonly Phrase Proximity = new("Proximity", "丧尸靠近");
    public static readonly Phrase GameDefault = new("Default", "默认");
    public static readonly Phrase NearestFirst = new("Nearest first", "优先最近");
    public static readonly Phrase CrawlersFirst = new("Crawlers first", "优先爬行者");
    public static readonly Phrase BiggestFirst = new("Biggest first", "优先最大");
    public static readonly Phrase WeakestFirst = new("Weakest first", "优先残血");
    public static readonly Phrase FastestFirst = new("Fastest first", "优先最快");

    // The Settings tab.
    public static readonly Phrase Saved = new("Setting saved.", "设置已保存。");

    /// <summary>The words page.js draws the panel, the HUD button's tip and the Layout bar with, by the key it looks them up by.</summary>
    public static readonly IReadOnlyList<(string Key, Phrase Phrase)> Page = new (string, Phrase)[]
    {
        ("listComma", JoinTexts.ListComma),
        ("twoSentences", JoinTexts.TwoSentences),
        ("broken", new("Broken", "损毁")),
        ("damaged", new("Damaged", "受损")),
        ("intact", new("Intact", "完好")),
        ("repairQueued", new("Repair queued", "已排队修理")),
        ("removeQueued", new("Removal queued", "已排队拆除")),
        ("repairAll", new("Repair all ({0})", "全部修理（{0}）")),
        ("clearAll", new("Clear all broken ({0})", "清除全部损毁（{0}）")),
        ("empty", new("No traps or barricades outside your home yet.", "家外面还没有陷阱或路障。")),
        ("unmanaged", new("Not switched while broken or not working", "损毁或不工作时不切换")),
        ("repair", new("Repair", "修理")),
        ("remove", new("Remove", "拆除")),
        ("escClose", new("Esc to close", "按 Esc 关闭")),
        ("tip", new("Repair or remove your outdoor defenses", "修理或拆除你的室外防御设施")),
        ("defenseList", new("Defense list", "防御列表")),
        ("defenseListKey", new("Defense list ({0})", "防御列表（{0}）")),
        ("title", Source),
        ("placed", new("{0} placed, {1} of {2} squares are yours", "已放置 {0} 个，{2} 格中 {1} 格属于你")),
        ("placedOnly", new("{0} placed", "已放置 {0} 个")),
        ("tabYard", new("Yard", "空地")),
        ("tabPower", new("Power", "供电")),
        ("tabSettings", new("Settings", "设置")),
        ("house", new("House", "房屋")),
        ("hint", new("Click a defense, a row number or a square", "点击防御设施、行号或格子")),
        ("window", new("Window", "窗户")),
        ("door", new("Door", "门")),
        ("road", new("Road side", "道路一侧")),
        ("offGridLabel", new("Not on the grid", "不在格子上")),
        ("legEmpty", new("Yours, empty", "你的空格")),
        ("legBuy", new("Not yours yet (Survival Points)", "尚未解锁（生存点）")),
        ("needsRepair", new("Needs repair", "需要修理")),
        ("shortOf", new("Not enough for every repair: {0}", "材料不够全部修理：{0}")),
        ("queuedCount", new("{0} queued", "{0} 个已排队")),
        ("allGood", new("All good", "一切正常")),
        ("nothingNeeds", new("Nothing needs repair.", "没有需要修理的防御设施。")),
        ("back", new("Back", "返回")),
        ("where", new("Row {0}, square {1}", "第 {0} 行，第 {1} 格")),
        ("offGrid", new("Not on the yard grid", "不在空地格子上")),
        ("condition", new("Condition", "耐久")),
        ("nothingToRepair", new("Nothing to repair", "无需修理")),
        ("onNow", new("On now", "当前通电")),
        ("offNow", new("Off now", "当前断电")),
        ("sameAsType", new("Same as every {0} ({1})", "与所有{0}相同（{1}）")),
        ("row", new("Row {0}", "第 {0} 行")),
        ("againstHouse", new("Against the house", "紧贴房屋")),
        ("rowInfo", new("Defenses: {0}. Your squares: {1} of {2}.", "防御设施：{0} 个。属于你的格子：{2} 格中 {1} 格。")),
        ("rowPrices", new("The other squares cost {0} Survival Points each.", "其余格子每格需要 {0} 生存点。")),
        ("repairRow", new("Repair row {0} ({1})", "修理第 {0} 行（{1}）")),
        ("emptySquare", new("Empty square", "空格")),
        ("notYours", new("Not yours yet", "尚未解锁")),
        ("buildHere", new("Build a defense here from the Layout screen.", "可在「规划模式」中在这里建造防御设施。")),
        ("installHere", new("Install a packed defense here:", "在这里安装已打包的防御设施：")),
        ("install", new("Install", "安装")),
        ("inYard", new("{0} in the yard", "院子里 {0} 个")),
        ("inBank", new("{0} in Package Bank", "Package Bank 中 {0} 个")),
        ("noPackages", new("No defense packages in the yard or in Package Bank.", "院子里和 Package Bank 中都没有防御设施包裹。")),
        ("unlockIt", new("Unlock it from the Layout screen.", "可在「规划模式」中解锁。")),
        ("youHave", new("You have {0}.", "你有 {0} 点。")),
        ("buy", new("Buy", "购买")),
        ("cancel", new("Cancel", "取消")),
        ("move", new("Move", "移动")),
        ("moveHint", new("Click one of your squares to move {0} there.", "点击一个属于你的格子，把{0}移动到那里。")),
        ("stopMoving", new("Stop moving", "停止移动")),
        ("movePlanned", new("A move is planned already. Cancel it under Planned to pick a new square.", "已经计划了移动。在「计划」中取消后可以重新选择格子。")),
        ("planned", new("Planned", "计划")),
        ("planInstall", new("Install {0} on row {1}, square {2}", "在第 {1} 行第 {2} 格安装{0}")),
        ("planMove", new("Move {0} to row {1}, square {2}", "把{0}移动到第 {1} 行第 {2} 格")),
        ("legPlan", new("Planned install or move", "计划安装或移动")),
        ("everyType", new("Every {0}", "所有{0}")),
        ("global", new("Global ({0})", "全局（{0}）")),
        ("ownList", new("Set on their own", "单独设置")),
        ("followType", new("Follow the type", "跟随类型")),
        ("noneOwn", new("None. Click a defense on the Yard tab to give it its own mode.", "无。在「空地」标签中点击防御设施即可单独设置模式。")),
        ("noPower", new("No powered defenses yet.", "还没有用电的防御设施。")),
        ("powerNote", new("Wave only: on during waves and while zombies are at the base. Proximity: on while a zombie is in range. Always on: never turns off. Default: the mod leaves it alone.", "仅尸潮：尸潮期间以及基地有丧尸时开启。丧尸靠近：有丧尸在范围内时开启。常开：始终开启。默认：本模组不管它。")),
        ("modeWaveOnly", WaveOnly),
        ("modeProximity", Proximity),
        ("modeAlwaysOn", AlwaysOn),
        ("modeDefault", GameDefault),
        ("tabTargets", new("Targets", "目标")),
        ("targetNote", new("Who a defense attacks first when more than one zombie is in range. Biggest first goes by full health, Weakest first by the health a zombie has left. Default: the game picks, and a gun goes by the button in its own menu. A zombie you mark for a gun by hand always goes first.", "射程内有多只丧尸时，防御设施先攻击谁。「优先最大」看血量上限，「优先残血」看剩余血量。「默认」由游戏决定，武器按它自己菜单里的按钮来选。你手动为武器指定的丧尸始终最优先。")),
        ("noTargetTypes", new("No defenses that can choose a target yet.", "还没有可以选择目标的防御设施。")),
        ("noneOwnTarget", new("None. Click a defense on the Yard tab to choose its targets.", "无。在「空地」标签中点击防御设施即可选择它的目标。")),
        ("targetNearest", NearestFirst),
        ("targetCrawlers", CrawlersFirst),
        ("targetBiggest", BiggestFirst),
        ("targetWeakest", WeakestFirst),
        ("targetFastest", FastestFirst),
        ("setTarget", new("Default target", "默认目标")),
        ("setTargetDesc", new("Who defenses with no target setting of their own attack first.", "没有单独设置目标的防御设施先攻击谁。")),
        ("setControls", new("Controls", "控制")),
        ("setCombat", new("Combat", "战斗")),
        ("setKey", new("Open the panel", "打开面板")),
        ("setKeyDesc", new("Key that opens and closes this window.", "打开和关闭此窗口的按键。")),
        ("keyNone", new("None", "无")),
        ("setLayout", new("Layout screen buttons", "「规划模式」按钮")),
        ("setLayoutDesc", new("Show Repair all, Clear all broken and Defense list on the Layout screen.", "在「规划模式」界面显示「全部修理」「清除全部损毁」「防御列表」按钮。")),
        ("setActions", new("Buy and move from the panel", "在面板中购买和移动")),
        ("setActionsDesc", new("Buy yard squares, move defenses and cancel planned installs and moves from the Yard tab. Installs and moves go in the same plan queue as on the Layout screen.", "在「空地」标签中购买格子、移动防御设施，以及取消计划中的安装和移动。安装和移动与「规划模式」使用同一个计划队列。")),
        ("setMode", new("Default power mode", "默认供电模式")),
        ("setModeDesc", new("The mode for powered defenses that have no setting of their own.", "没有单独设置的用电防御设施所用的模式。")),
        ("setRange", new("Proximity range", "靠近范围")),
        ("setRangeDesc", new("How close a zombie must come to turn a Proximity defense on, 1 to 100 meters.", "丧尸进入多少米内时开启设为「丧尸靠近」的防御设施，1 到 100 米。")),
        ("meters", new("{0} m", "{0} 米")),
        ("setCrawler", new("Crawler dodge chance", "「爬行者丧尸」闪避概率")),
        ("setCrawlerDesc", new("Chance a Crawler Zombie dodges a hit from the Mechanical Chainsaw or the High-Speed Chainsaw. In the base game it's 100%.", "「爬行者丧尸」闪避「机械电锯」和「高速电锯」攻击的概率。不装模组时为 100%。")),
        ("setArmored", new("Armored crawler dodge chance", "「重甲爬行者丧尸」闪避概率")),
        ("setArmoredDesc", new("Chance an Armored Crawler Zombie dodges a hit from the Mechanical Chainsaw or the High-Speed Chainsaw. In the base game it's 100%.", "「重甲爬行者丧尸」闪避「机械电锯」和「高速电锯」攻击的概率。不装模组时为 100%。")),
        ("setRate", new("Device attack rate", "防御设施攻击频率")),
        ("setRateDesc", new("How often defense devices strike, 0.25 to 10.", "防御设施攻击的频率，0.25 到 10。")),
        ("setWaves", new("Work during waves", "尸潮期间操作")),
        ("setWavesDesc", new("Repair, remove, install and move defenses while a zombie wave is on. Without this, they wait until the wave ends.", "尸潮进行时也可修理、拆除、安装和移动防御设施。不开启时要等尸潮结束才能操作。")),
        ("setUnlocks", new("Unlocks", "提前解锁")),
        ("setDoors", new("Door upgrades from day one", "第一天起解锁门的升级")),
        ("setDoorsDesc", new("Advanced Repair and Advanced Reinforce on doors, with their recipes, from the first day of a story run. The base game gives them on days 2 and 5.", "剧情模式第一天起即可对门使用「高级修理」「高级加固」，并获得对应配方。游戏本来在第 2 天和第 5 天提供。")),
        ("setWindows", new("Window upgrades from day one", "第一天起解锁窗户的升级")),
        ("setWindowsDesc", new("Advanced Repair, Advanced Reinforce and Reinforce Window on windows, with their recipes, from the first day of a story run. The base game gives them on days 13 and 14.", "剧情模式第一天起即可对窗户使用「高级修理」「高级加固」「加固窗户」，并获得对应配方。游戏本来在第 13 天和第 14 天提供。")),
        ("setForts", new("Reinforce Fortifications from day one", "第一天起解锁「强化加固」")),
        ("setFortsDesc", new("Reinforce Fortifications on doors and windows, with its recipe, from the first day of a story run. The base game gives it on day 54.", "剧情模式第一天起即可对门窗使用「强化加固」，并获得对应配方。游戏本来在第 54 天提供。")),
        ("keyClose", new("{0} or Esc to close", "按 {0} 或 Esc 关闭")),
        ("noSettings", new("Settings are not available right now.", "现在无法读取设置。")),
        ("tabList", new("All defenses", "全部防御设施")),
        ("lowAmmo", new("Low on ammo", "弹药不足")),
        ("poweredOn", new("Powered on", "已通电")),
        ("points", new("Survival Points", "生存点")),
        ("search", new("Search defenses", "搜索防御设施")),
        ("all", new("All", "全部")),
        ("queuedChip", new("Queued", "已排队")),
        ("powered", new("Uses power", "用电")),
        ("canUpgradeChip", new("Can be upgraded", "可升级")),
        ("noMatch", new("No defenses match.", "没有符合条件的防御设施。")),
        ("ammo", new("Ammo and fuel", "弹药和燃料")),
        ("reloadAll", new("Reload all ({0})", "全部装填（{0}）")),
        ("reload", new("Reload", "装填")),
        ("reloadQueued", new("Reload queued", "已排队装填")),
        ("upgradeQueued", new("Upgrade queued", "已排队升级")),
        ("full", new("Full", "已满")),
        ("lowCount", new("Low on ammo or fuel: {0}", "弹药或燃料不足：{0} 个")),
        ("upgrade", new("Upgrade", "升级")),
        ("upgradesTo", new("Upgrades to", "可升级为")),
        ("upgradeAsk", new("Use these materials for the upgrade?", "使用这些材料进行升级？")),
        ("stats", new("Stats", "属性")),
        ("level", new("Level {0}", "等级 {0}")),
        ("onCount", new("{0} of {1} on", "{1} 个中 {0} 个通电")),
        ("seconds", new("{0} s", "{0} 秒")),
        ("stat_damage", new("Damage", "伤害")),
        ("stat_burst", new("Shots per burst", "每次连射发数")),
        ("stat_every", new("Time between attacks", "攻击间隔")),
        ("stat_range", new("Range", "范围")),
        ("stat_targets", new("Zombies hit at once", "同时攻击的丧尸数")),
        ("stat_counter", new("Damage to zombies that hit it", "对攻击它的丧尸造成的伤害")),
        ("stat_slowMove", new("Slows walking by", "移动速度降低")),
        ("stat_slowAttack", new("Slows attacks by", "攻击速度降低")),
        ("stat_slowTime", new("Slowed for", "减速持续时间")),
        ("stat_burn", new("Burn damage per second", "每秒燃烧伤害")),
        ("stat_burnTime", new("Burns for", "燃烧持续时间")),
        ("stat_blast", new("Blast damage", "爆炸伤害")),
        ("stat_blastRange", new("Blast radius", "爆炸半径")),
        ("stat_zoneDamage", new("Damage per second", "每秒伤害")),
        ("stat_lureRange", new("Lures zombies within", "吸引丧尸的范围")),
        ("stat_lureChance", new("Chance to lure", "吸引几率")),
        ("stat_lureMax", new("Zombies lured at once", "同时吸引的丧尸数")),
        ("stat_lightRange", new("Light range", "照明范围")),
        ("stat_lightDamage", new("Extra damage to lit zombies", "被照亮的丧尸受到的额外伤害")),
        ("stat_holds", new("Can hold", "容量")),
        ("stat_powerPerHit", new("Power per hit", "每次攻击耗电")),
    };

    /// <summary>The counts page.js reads by name: "name.one" for one and "name" for any other number, which goes in {0}.</summary>
    public static readonly IReadOnlyList<(string Key, Counted Counted)> PageCounts = new (string, Counted)[]
    {
        ("rowsOut", new(new("{0} row out from the house", "离房屋 {0} 行"), new("{0} rows out from the house", "离房屋 {0} 行"))),
        ("rowPrice", new(new("The other squares cost {0} Survival Point each.", "其余格子每格需要 {0} 生存点。"), new("The other squares cost {0} Survival Points each.", "其余格子每格需要 {0} 生存点。"))),
        ("unlockFor", new(new("Unlock it from the Layout screen for {0} Survival Point.", "可在「规划模式」中花费 {0} 生存点解锁。"), new("Unlock it from the Layout screen for {0} Survival Points.", "可在「规划模式」中花费 {0} 生存点解锁。"))),
        ("costs", new(new("It costs {0} Survival Point.", "需要 {0} 生存点。"), new("It costs {0} Survival Points.", "需要 {0} 生存点。"))),
        ("buyAsk", new(new("Spend {0} Survival Point on this square?", "花费 {0} 生存点购买这个格子？"), new("Spend {0} Survival Points on this square?", "花费 {0} 生存点购买这个格子？"))),
    };

    /// <summary>The words page.js reads by name, sent in the game's language and again when the translation changes.</summary>
    public static readonly ExiledToolkit.Web.PageWords Words = new("window.__sldefenseWords", Page, PageCounts);

    public static IReadOnlyList<Counted> Counts { get; } = new[]
    {
        AlreadyRepairing, Repairing, RepairingMore, AlreadyClearing, Removing, RemovingMore, StartRepairFailed, StartRemovalFailed, Bought,
        Reloading, AlreadyReloading,
    };

    public static IReadOnlyList<Phrase> All { get; } = Collect();

    private static List<Phrase> Collect()
    {
        var all = new List<Phrase>
        {
            NotReady, WaveLocked, AwayFromHome, InLayout, QueueBusy, AllRepaired, NoneBroken, Gone, NotQueuedRepair, NotQueuedRemoval,
            QueuedRepair, QueuedRemoval, NothingRepaired, NothingCleared,
            SquareTaken, NoPackage, InstallBusy, NoFreeSpot, BankFailed, NotInstalled, Installing, TakenOutOfBank,
            BeingRemoved, BeingRepaired, BeingUpgraded, RefusedByQueue, ShortOfMaterials, ShortfallNamed, AndMore, CantRepairCount, CantRepairCountWhy,
            AlreadyQueuedRepair, QueuedForRemoval, NeedsNoRepair, CantRepairWhy, CantRepair, CantRepairShort, AlreadyQueuedRemoval,
            QueuedForRepair, NotAllowed, Needs, RepairQueuedFirst, NeedItem, OutOfStamina, UnnamedItem,
            NoWorld, ReadFailed, NoRepair, CostUnreadable, CheckFailed, Failed,
            NoSave, Unreadable, NoGame, NoSwitch, NoTargets, NotSaved, DefenseSet, DefenseFollowsType, TypeSet, TypeFollowsGlobal,
            AlwaysOn, WaveOnly, Proximity, GameDefault, NearestFirst, CrawlersFirst, BiggestFirst, WeakestFirst, FastestFirst, Saved,
            ActionsOff, AlreadyYours, CantBuy, NotBought, NotOwned, SameSquare, MoveQueued, NotMoved, Moving, PlanGone, NotCancelled,
            Cancelled, BuyWaveLocked, PointsUnreadable, BuyHidden, BuyNeedsLevel, BuyNotNextToOwned, BuyShort,
            QueuedReload, QueuedUpgrade, NotQueuedReload, NotQueuedUpgrade, StartReloadFailed, StartUpgradeFailed, AllLoaded, AlreadyQueuedReload, AlreadyQueuedUpgrade,
            IsFull, TakesNoSupply, TopLevel, CantReloadWhy, CantReload, CantUpgradeWhy, CantUpgrade, NoneLeft, NoItemsLeft, NothingReloaded, BlockedBecause, TooTired,
            UpgradeQueuedFirst,
        };

        foreach (var counted in Counts.Concat(PageCounts.Select(count => count.Counted)))
        {
            all.Add(counted.One);
            all.Add(counted.Many);
        }

        // The page's mode words are the power phrases above, listed once. The list comma and sentence join are the
        // Toolkit's, with no words of their own to translate.
        foreach (var (_, phrase) in Page)
        {
            if (!all.Contains(phrase) && phrase != JoinTexts.ListComma && phrase != JoinTexts.TwoSentences) all.Add(phrase);
        }

        return all;
    }
}
