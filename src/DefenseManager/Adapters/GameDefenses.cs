using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DefenseManager.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using UnityEngine;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using Material = DefenseManager.Core.Material;

namespace DefenseManager.Adapters;

/// <summary>
/// The game's side of a defense press. Every read goes through the game's logic layer: the home's furniture in the
/// defense slot (the traps and barricades outside; doors and windows sit in other slots), their durability, the tower
/// repair cost and the condition check behind each defense's Repair button. A job is the same action the defense's
/// own menu lines up. Each call fails soft: an exception is logged once per kind of call and answered as a refusal.
/// </summary>
internal sealed class GameDefenses : IDefenseGame
{
    internal const int DefenseSlot = 10;
    private const int RepairFunc = 9121;
    private const int ReloadFunc = 9132;
    private const int UpgradeFunc = 9134;
    private const int DefaultRemoveFunc = 299;
    private const int DefaultRepairAction = 9121;
    private const int DefaultRemoveAction = 199;
    private static string NoWorld => Texts.NoWorld.Pick(GameLanguage.IsChinese());
    private static string ReadFailed => Texts.ReadFailed.Pick(GameLanguage.IsChinese());
    private static string NoRepair => Texts.NoRepair.Pick(GameLanguage.IsChinese());
    private static string CostUnreadable => Texts.CostUnreadable.Pick(GameLanguage.IsChinese());
    private static string CheckFailed => Texts.CheckFailed.Pick(GameLanguage.IsChinese());

    private static readonly IReadOnlyDictionary<int, int> NoCost = new Dictionary<int, int>();
    private static readonly Comparer<QueuedPlan> ById = Comparer<QueuedPlan>.Create((a, b) => a.Id.CompareTo(b.Id));

    private readonly Action<string> _log;
    private readonly HashSet<string> _reportedFailures = new();

    /// <summary>Defense id to the actions its own menu would line up, from the latest read. Every press reads before it queues.</summary>
    private readonly Dictionary<long, JobActions> _actions = new();

    private static readonly Func<Task<(IconIndex Icons, string Note)>> ScanIcons = WebIcons.StartScan;

    private readonly IconLoad _icons;
    private readonly GameYard _yard;
    private readonly DefenseParts _parts;
    private readonly JobQueue _jobs;
    private int _loggedDefenseCount = -1;

    /// <summary>Whether this read has the character's jobs. If not, each defense asks the game, as before.</summary>
    private bool _hasJobs;

    // The panel reads every second. What a defense or a material shows (its name, icon and the actions behind its
    // buttons) comes from table rows that never change, so each is read once per table, language and icon set.
    private readonly RowCache<TableKey, FurnitureFacts> _furniture = new();
    private readonly RowCache<TableKey, ItemFacts> _items = new();
    private readonly GameTowers _towers = new();
    private readonly StockClock _stockClock = new(() => DateTime.UtcNow);
    private readonly Dictionary<int, int> _otherStock = new();
    private readonly Dictionary<int, (TowerUpgradeBlock Block, string? Tip)> _upgradeBlocks = new();
    private readonly Dictionary<long, string?> _reloadBlocks = new();
    private readonly Dictionary<int, DefensePart> _partOfType = new();
    private readonly Dictionary<int, TowerDeviceComponent> _deviceOfSupply = new();
    private int? _staminaRule;
    private Il2CppSystem.Collections.Generic.List<string>? _cells;

    // What a repair cost is worked out from, read once per read: the part every repair takes, and each type's
    // durability per part.
    private int? _partItemId;
    private readonly Dictionary<int, float> _hpPerUnit = new();

    /// <summary>The world as last found, so the Layout check, made every frame, does not ask the game for it each time.</summary>
    private BattleLogicWorld? _world;

    public GameDefenses(Action<string> log, DefenseParts parts)
    {
        _log = log;
        _icons = new IconLoad(log);
        _yard = new GameYard(log);
        _parts = parts;
        _jobs = new JobQueue(log);
    }

    /// <summary>What a furniture row gives a defense, or null for a row that is not a defense.</summary>
    private sealed record FurnitureFacts(string Name, string? Icon, bool IsElectrical, bool HasRepair, int RepairConditionSetId, JobActions Actions, int ReloadConditionSetId);

    /// <summary>The action behind each menu button. Null for a button this type does not have.</summary>
    private sealed record JobActions(int Repair, int Remove, int? Reload, int? Upgrade);

    private sealed record ItemFacts(string Name, string? Icon);

    public DefenseRead Read()
    {
        try
        {
            return ReadSurvey();
        }
        catch (Exception ex)
        {
            ReportOnce("read", ex);

            return new DefenseRead.NotReady(ReadFailed);
        }
    }

    /// <summary>
    /// Lines up a job on the defense the way its menu buttons do, without starting it. A removal lined up
    /// here skips the menu's are-you-sure box: that box belongs to the menu, not to the action.
    /// </summary>
    public bool TryQueue(Job job, long defenseId)
    {
        try
        {
            var role = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetLeadingRole();

            if (role == null || !_actions.TryGetValue(defenseId, out var actions)) return false;

            int? actionId = job switch
            {
                Job.Repair => actions.Repair,
                Job.Remove => actions.Remove,
                Job.Reload => actions.Reload,
                Job.Upgrade => actions.Upgrade,
                _ => throw new ArgumentOutOfRangeException(nameof(job), job, "unknown job"),
            };

            if (actionId is not { } action) return false;

            role.AddLeadingRoleAction(action, defenseId, Vector3.zero, Quaternion.identity);
            _log($"lined up {job} of defense {defenseId} (action {action})");

            return true;
        }
        catch (Exception ex)
        {
            ReportOnce("queue", ex);

            return false;
        }
    }

    /// <summary>
    /// Starts the lined-up jobs as one batch. When that throws, the line is cleared so the next press does not read the
    /// stranded jobs as work in progress. That empties only the role's not-yet-started action cache, which held just
    /// this press's jobs; actions already in the character's queue are not touched.
    /// </summary>
    public bool TryStart()
    {
        LeadingRole? role = null;

        try
        {
            role = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetLeadingRole();

            if (role == null) return false;

            role.DoLeadingRoleActionCache();

            return true;
        }
        catch (Exception ex)
        {
            ReportOnce("start", ex);

            if (role != null) ClearLine(role);

            return false;
        }
    }

    /// <summary>
    /// Where the player is: in no game, on an expedition, or at home with the defenses. Cheap enough for every refresh:
    /// the home check reads two map ids off the character, and looks up two map rows only when they differ. A failed
    /// home check counts as away.
    /// </summary>
    public Where Locate()
    {
        try
        {
            var game = LoadedGame();
            _world = game?.World;

            if (game == null) return Where.NoGame;

            return IsHome(game.Value.Agents) ? Where.Home : Where.Away;
        }
        catch (Exception ex)
        {
            ReportOnce("game check", ex);

            return Where.NoGame;
        }
    }

    /// <summary>
    /// True while the game's Layout screen (its plan mode) is up. Layout pauses the game's logic, so jobs lined up there
    /// are kept but wait until the player leaves it. Asked every frame, so the world is kept between frames rather than
    /// asked of the game each time (each ask makes a new wrapper object); <see cref="Locate"/>, run every second, picks
    /// up a new world after a load, and a world the game has let go is dropped at once.
    /// </summary>
    public bool IsInLayout()
    {
        try
        {
            // The world's address and its plan mode flag are read as fields: the game's IsInstanceCreated and IsPlanMode
            // only return them, but through interop each call boxes its answer, every frame.
            var pointer = GameSingleton.Pointer<BattleLogicWorld>();

            if (pointer == IntPtr.Zero)
            {
                _world = null;

                return false;
            }

            if (_world is not { } world || world.Pointer != pointer) _world = world = BaseSingleton<BattleLogicWorld>.Instance;

            return world._IsPlanMode_k__BackingField;
        }
        catch (Exception ex)
        {
            ReportOnce("layout check", ex);

            return false;
        }
    }

    private DefenseRead ReadSurvey()
    {
        var game = LoadedGame();

        if (game == null) return new DefenseRead.NoGame();

        var (world, config, agents, role) = game.Value;
        var actions = world._ActionManager;
        var conditions = world._ConditionSetManager;

        if (actions == null || conditions == null) return new DefenseRead.NotReady(NoWorld);

        _actions.Clear();
        _partItemId = null;
        _hpPerUnit.Clear();
        _icons.Start(ScanIcons);
        ReadJobs(actions, role);

        var isChinese = GameLanguage.IsChinese();
        var tables = new TableKey(config.Pointer.ToInt64(), isChinese, _icons.Current);

        if (_furniture.Follow(tables)) _staminaRule = null;

        _items.Follow(tables);
        _towers.Follow(tables);
        _partOfType.Clear();
        _deviceOfSupply.Clear();

        var plans = world._InstallPlanManager;
        var load = GamePower.ReadLoad(world);
        var defenses = ReadDefenses(agents, config, load, actions, conditions, world._PowerManager, plans, role.InstanceId, tables.Icons);
        var materials = ReadMaterials(config, defenses, tables.Icons);
        ForgetOldStock();

        var kinds = ReadKinds(config, tables.Icons);
        var others = ReadOthers(config, kinds, materials, tables.Icons);
        var isWaveLocked = !WaveLockPatch.AllowsWaves && (world._TowerWaveManager?.IsWaveOperationLocked() ?? false);
        var survey = new Survey(defenses, PositionOf(role), materials, ReadQueueOnStart(role, actions), isWaveLocked, IsHome(agents), ReadStamina(config, role), isChinese, _yard.Read(world, config, load),
            ReadPackages(config, agents, role, plans, tables.Icons), IsInstalling(plans), ReadSurvivalPoints(world), ReadDefenseLevel(), ReadPlans(config, agents, actions, role.InstanceId, plans, tables.Icons), kinds, others);

        LogDefenseCount(defenses.Count);

        return new DefenseRead.Ready(survey);
    }

    /// <summary>
    /// Takes one banked package of the defense out of Package Bank onto a free yard spot, through that mod's own take-out.
    /// </summary>
    public long TakeOutOfBank(int configId)
    {
        var id = OptionalBank.TakeOut(configId, _log);

        _log(id > 0 ? $"took defense {configId} out of Package Bank as package {id}" : $"Package Bank gave no package of defense {configId} ({id})");

        return id;
    }

    /// <summary>
    /// Picks the square for the package the way the Layout screen does after the player picks a package: the game runs
    /// every install check, shows its own reason when it refuses, and otherwise has the character carry the package over
    /// and install it. The package is set as the pending one only for this call, so a later click in Layout installs
    /// nothing by surprise. A Wire Mesh or a Fuel Trench goes in unturned: the panel has no way to turn one, and one the
    /// player holds turned in Layout says nothing about this package. It worked when the game has the package bound for
    /// that square afterwards.
    /// </summary>
    public bool TryInstall(long bagId, string square)
    {
        InstallPlanManager? plans = null;

        try
        {
            plans = GameSingleton.Existing<BattleLogicWorld>()?._InstallPlanManager;

            if (plans == null) return false;

            plans._PendingBagFurnitureId_k__BackingField = bagId;
            plans._heldTurned = false;
            plans.OnSelectBuildingPos(square, Vector3.zero);

            var targets = plans.PendingInstallTargets;
            var isBound = targets != null && targets.TryGetValue(bagId, out var node) && node == square;

            _log(isBound ? $"installing package {bagId} on {square}" : $"the game would not install package {bagId} on {square}");

            return isBound;
        }
        catch (Exception ex)
        {
            ReportOnce("install", ex);

            return false;
        }
        finally
        {
            ClearPending(plans, bagId);
        }
    }

    private void ClearPending(InstallPlanManager? plans, long bagId)
    {
        try
        {
            if (plans == null) return;
            if (plans._PendingBagFurnitureId_k__BackingField == bagId) plans._PendingBagFurnitureId_k__BackingField = -1;

            plans.RefreshHeldTurn();
        }
        catch (Exception ex)
        {
            ReportOnce("clear the pending install", ex);
        }
    }

    /// <summary>
    /// The defense packages in the yard's package spots that are not already bound for a square, and those banked in
    /// Package Bank when it is installed. A spot whose package cannot be read is skipped.
    /// </summary>
    private IReadOnlyList<DefensePackage> ReadPackages(ConfigManager config, AgentManager agents, LeadingRole role, InstallPlanManager? plans, IconIndex icons)
    {
        var yard = new List<(int ConfigId, long BagId)>();
        var points = AgentTools.GetAgentComponent<BuildComponent>(role)?._PackagePointMap_k__BackingField;
        var bound = plans?.PendingInstallTargets;

        if (points != null)
        {
            foreach (var point in points)
            {
                if (!PackageSpots.IsYardSpot(point.Value) || (bound != null && bound.ContainsKey(point.Key))) continue;

                var bag = agents.GetAgent(point.Key)?.TryCast<BagFurniture>();

                if (bag == null || bag._IsDoorBox_k__BackingField) continue;

                yard.Add((bag._FurnitureConfigId_k__BackingField, point.Key));
            }
        }

        yard.Sort((a, b) => a.BagId.CompareTo(b.BagId));

        return PackageSpots.Gather(yard, OptionalBank.Banked(_log), configId => FactsOf(config, configId, icons) is { } facts ? (facts.Name, facts.Icon) : null);
    }

    /// <summary>
    /// Buys the square the way the Layout screen does: pick it, then buy what is picked. The game checks the Defense
    /// level, the squares next to it and the Survival Points itself. Its Buy takes every picked square, so squares the
    /// player had picked on the Layout screen are set aside first and put back after. It worked when the game
    /// counts the square as open afterwards.
    /// </summary>
    public bool TryBuy(string square)
    {
        try
        {
            var rings = GameSingleton.Existing<BattleLogicWorld>()?._TowerRingUnlockManager;

            if (rings?._picked == null) return false;

            var isBought = SquareBuy.Buy(new LayoutPicks(rings), square);

            _log(isBought ? $"bought yard square {square}" : $"the game would not sell yard square {square}");

            return isBought;
        }
        catch (Exception ex)
        {
            ReportOnce("buy", ex);

            return false;
        }
    }

    /// <summary>
    /// Picks the square for the defense the way the Layout screen does after the player presses Move: the game runs
    /// every move check, shows its own reason when it refuses, and otherwise has the character carry the defense over.
    /// The defense is set as the one to move only for this call, as with an install. The game reads its turn first, so a
    /// Wire Mesh or a Fuel Trench placed turned stays turned. It worked when the game has the
    /// defense headed for that square afterwards.
    /// </summary>
    public bool TryMove(long defenseId, string square)
    {
        InstallPlanManager? plans = null;

        try
        {
            plans = GameSingleton.Existing<BattleLogicWorld>()?._InstallPlanManager;

            if (plans == null) return false;

            plans._PendingMoveFurnitureId_k__BackingField = defenseId;
            plans.RefreshHeldTurn();
            plans.OnSelectBuildingPos(square, Vector3.zero);

            var targets = plans.PendingMoveTargets;
            var isHeaded = targets != null && targets.TryGetValue(defenseId, out var node) && node == square;

            _log(isHeaded ? $"moving defense {defenseId} to {square}" : $"the game would not move defense {defenseId} to {square}");

            return isHeaded;
        }
        catch (Exception ex)
        {
            ReportOnce("move", ex);

            return false;
        }
        finally
        {
            ClearPendingMove(plans, defenseId);
        }
    }

    private void ClearPendingMove(InstallPlanManager? plans, long defenseId)
    {
        try
        {
            if (plans == null) return;
            if (plans._PendingMoveFurnitureId_k__BackingField == defenseId) plans._PendingMoveFurnitureId_k__BackingField = -1;

            plans.RefreshHeldTurn();
        }
        catch (Exception ex)
        {
            ReportOnce("clear the pending move", ex);
        }
    }

    /// <summary>
    /// Takes the plan's action out of the character's queue, as the queue's own cancel does (LeadingRole's
    /// RemoveLeadingRoleAction on the action's parent), then drops the plan's target so the square is free again. It
    /// worked when no such action is left.
    /// </summary>
    public bool TryCancel(PlanKind kind, long id)
    {
        try
        {
            var game = LoadedGame();

            if (game == null) return false;

            var (world, _, agents, role) = game.Value;
            var plans = world._InstallPlanManager;
            var actions = world._ActionManager;

            if (plans == null || actions == null || PlanActionId(plans, agents, kind, id) is not { } actionId) return false;
            if (PlanParent(actions.GetActionSource(role.InstanceId), actionId, id) is not { } parentId) return false;

            role.RemoveLeadingRoleAction(parentId);

            if (kind == PlanKind.Install) plans.ClearInstallData(id);
            else plans.ClearMoveData(id);

            var isCancelled = PlanParent(actions.GetActionSource(role.InstanceId), actionId, id) == null;

            _log(isCancelled ? $"cancelled the planned {kind} of {id}" : $"the game kept the planned {kind} of {id}");

            return isCancelled;
        }
        catch (Exception ex)
        {
            ReportOnce("cancel", ex);

            return false;
        }
    }

    /// <summary>The action the game lines up for the plan: its install action, or the move action of that piece.</summary>
    private static int? PlanActionId(InstallPlanManager plans, AgentManager agents, PlanKind kind, long id)
    {
        if (kind == PlanKind.Install) return plans.GetInstallActionId();

        var furniture = agents.GetAgent(id)?.TryCast<Furniture>();

        return furniture == null ? null : plans.GetMoveActionId(furniture);
    }

    /// <summary>The parent of the character's action with that id and target, current or queued; null when there is none.</summary>
    private static long? PlanParent(AgentActionSource? source, int actionId, long targetId)
    {
        if (source == null) return null;
        if (IsPlanAction(source.CurrentAction, actionId, targetId)) return source.CurrentAction.ParentId;

        var queued = source.ActionList;

        for (var i = 0; queued != null && i < queued.Count; i++)
        {
            if (IsPlanAction(queued[i], actionId, targetId)) return queued[i].ParentId;
        }

        return null;
    }

    private static bool IsPlanAction(AgentAction? action, int actionId, long targetId) => action != null && action.ActionId == actionId && action.TargetId == targetId;

    /// <summary>What the player has to spend on yard squares; null when it cannot be read, so nothing is promised.</summary>
    private int? ReadSurvivalPoints(BattleLogicWorld world)
    {
        try
        {
            return world._SurvivalResultsManager?.GetSurvivalPoint();
        }
        catch (Exception ex)
        {
            ReportOnce("survival points", ex);

            return null;
        }
    }

    /// <summary>The Defense level the game's yard square checks read (TowerRingUnlockManager's own level read); null when it cannot be read.</summary>
    private int? ReadDefenseLevel()
    {
        try
        {
            return TowerRingUnlockManager.GetDefenseLevel();
        }
        catch (Exception ex)
        {
            ReportOnce("defense level", ex);

            return null;
        }
    }

    /// <summary>
    /// The installs and moves of defenses waiting in the game's plan queue: the targets InstallPlanManager keeps, each
    /// only while the character still has an action for it, since the game clears a stale target only later. Null
    /// when the queue cannot be read.
    /// </summary>
    private IReadOnlyList<QueuedPlan>? ReadPlans(ConfigManager config, AgentManager agents, ActionManager actions, long roleId, InstallPlanManager? plans, IconIndex icons)
    {
        if (plans == null) return null;

        try
        {
            var found = new List<QueuedPlan>();

            AddPlans(found, PlanKind.Install, plans.PendingInstallTargets, id => agents.GetAgent(id)?.TryCast<BagFurniture>()?._FurnitureConfigId_k__BackingField);
            AddPlans(found, PlanKind.Move, plans.PendingMoveTargets, id => agents.GetAgent(id)?.TryCast<Furniture>()?.AgentConfigId);

            return found;
        }
        catch (Exception ex)
        {
            ReportOnce("plan queue", ex);

            return null;
        }

        void AddPlans(List<QueuedPlan> found, PlanKind kind, Il2CppSystem.Collections.Generic.Dictionary<long, string>? targets, Func<long, int?> configIdOf)
        {
            if (targets == null) return;

            var start = found.Count;

            foreach (var target in targets)
            {
                if (!HasJobFor(actions, roleId, target.Key)) continue;
                if (configIdOf(target.Key) is not { } configId || FactsOf(config, configId, icons) is not { } facts) continue;

                found.Add(new QueuedPlan(kind, target.Key, target.Value, facts.Name, facts.Icon));
            }

            found.Sort(start, found.Count - start, ById);
        }
    }

    /// <summary>The game runs one install at a time; a failed check counts as not installing, and the game's check still stops a second one.</summary>
    private bool IsInstalling(InstallPlanManager? plans)
    {
        try
        {
            return plans?.IsInstallInProgress() ?? false;
        }
        catch (Exception ex)
        {
            ReportOnce("install check", ex);

            return false;
        }
    }

    /// <summary>Null on the title screen, while a save loads and in the prologue.</summary>
    internal static (BattleLogicWorld World, ConfigManager Config, AgentManager Agents, LeadingRole Role)? LoadedGame()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var role = agents?.GetLeadingRole();

        if (world == null || config == null || agents == null || role == null || !IsAfterDisaster(world)) return null;

        return (world, config, agents, role);
    }

    /// <summary>
    /// False in the prologue, before the disaster. This is the game's test (SceneRatManager.IsPostDisaster reads
    /// the same field), done here without the game's singleton lookup.
    /// </summary>
    private static bool IsAfterDisaster(BattleLogicWorld world) => world._GameTimeManager?.WorldStateType == WorldStateType.PostDisaster;

    /// <summary>One defense that cannot be read is left out of the panel; the rest still are.</summary>
    private List<Defense> ReadDefenses(AgentManager agents, ConfigManager config, GameLoad load, ActionManager actions, ConditionSetManager conditions, PowerManager? power, InstallPlanManager? plans, long roleId, IconIndex icons)
    {
        var parts = _parts.Read(agents, config, load);
        var defenses = new List<Defense>(parts.Count);

        for (var i = 0; i < parts.Count; i++)
        {
            try
            {
                if (ReadDefense(parts[i], config, actions, conditions, power, plans, roleId, icons) is { } defense) defenses.Add(defense);
            }
            catch (Exception ex)
            {
                ReportOnce("defense read", ex);
            }
        }

        return defenses;
    }

    /// <summary>
    /// The slot is checked against the furniture table too: the game's Repair button test
    /// (Furniture.ShouldShowTowerRepairBtn) does the same before it reads the durability.
    /// </summary>
    private Defense? ReadDefense(DefensePart part, ConfigManager config, ActionManager actions, ConditionSetManager conditions, PowerManager? power, InstallPlanManager? plans, long roleId, IconIndex icons)
    {
        var facts = FactsOf(config, part.ConfigId, icons);

        if (facts == null || !part.TryReadState(out var state)) return null;

        var position = part.Position();
        var (cost, blockedReason) = state.IsDamaged ? ReadRepair(part, config, conditions, facts, state) : (NoCost, null);
        var queued = ReadQueued(actions, roleId, part.Id, facts);
        _actions[part.Id] = facts.Actions;
        _partOfType.TryAdd(part.ConfigId, part);

        return new Defense(
            part.Id,
            part.ConfigId,
            facts.Name,
            facts.Icon,
            state.Current,
            state.Max,
            state.IsBroken,
            position,
            cost,
            blockedReason,
            queued.Repair,
            queued.Removal,
            facts.IsElectrical ? ReadPower(part, state, power) : null,
            CoveredSquares(plans, part, position),
            ReadSupply(part, config, conditions, facts, queued.Reload),
            queued.Upgrade);
    }

    /// <summary>A defense whose ammo cannot be read shows none, and the rest of it still shows.</summary>
    private Supply? ReadSupply(DefensePart part, ConfigManager config, ConditionSetManager conditions, FurnitureFacts facts, bool isQueued)
    {
        if (facts.Actions.Reload is null || part.Device is not { } device) return null;

        try
        {
            if (_towers.SupplyOf(device) is not { } supply) return null;

            _deviceOfSupply.TryAdd(supply.ItemId, device);

            if (isQueued) return supply with { IsReloadQueued = true };

            return supply.IsFull ? supply : supply with { BlockedReason = WhyReloadRefused(config, conditions, facts.ReloadConditionSetId, part.Id) };
        }
        catch (Exception ex)
        {
            ReportOnce("supply read", ex);

            return null;
        }
    }

    /// <summary>Counts the home's items again on the next read, for a press that must not go by counts a few seconds old.</summary>
    public void ForgetStock() => _stockClock.Forget();

    /// <summary>
    /// Every few seconds, forgets the ammo and part counts and asks the game again what stops each type's upgrade and each reload. What
    /// is asked for below is then read anew.
    /// </summary>
    private void ForgetOldStock()
    {
        if (!_stockClock.IsDue()) return;

        _otherStock.Clear();
        _upgradeBlocks.Clear();
        _reloadBlocks.Clear();
    }

    /// <summary>What each type here does and upgrades to.</summary>
    private Dictionary<int, DefenseKind> ReadKinds(ConfigManager config, IconIndex icons)
    {
        var kinds = new Dictionary<int, DefenseKind>();

        foreach (var (configId, part) in _partOfType)
        {
            try
            {
                if (_towers.Of(config, configId) is { } tower) kinds[configId] = KindOf(config, configId, part, tower, icons);
            }
            catch (Exception ex)
            {
                ReportOnce("kind read", ex);
            }
        }

        return kinds;
    }

    private DefenseKind KindOf(ConfigManager config, int configId, DefensePart part, TowerFacts tower, IconIndex icons)
    {
        var plain = new DefenseKind(configId, tower.Tier, tower.Stats, PicksTargets: tower.PicksTargets);

        if (_actions.TryGetValue(part.Id, out var actions) && actions.Upgrade is null) return plain;

        var nextId = TowerUpgradeRules.GetUpgradeTargetId(configId);

        if (nextId <= 0 || FactsOf(config, nextId, icons) is not { } next) return plain;

        var (block, tip) = UpgradeBlockOf(configId, part);

        if (block == TowerUpgradeBlock.NotUpgradable) return plain;

        return plain with
        {
            Next = new NextLevel(next.Name, next.Icon, _towers.Of(config, nextId)?.Stats ?? Array.Empty<Stat>()),
            Parts = tower.Parts,
            BlockedReason = block == TowerUpgradeBlock.None ? null : tip ?? "",
        };
    }

    /// <summary>
    /// The game's test for the upgrade, without the materials: those differ for each defense and are worked out
    /// from the counts. What it does test (the Defense level, a role's lock, a wave) is the same for the whole type.
    /// </summary>
    private (TowerUpgradeBlock Block, string? Tip) UpgradeBlockOf(int configId, DefensePart part)
    {
        if (_upgradeBlocks.TryGetValue(configId, out var known)) return known;

        var block = TowerUpgradeRules.Evaluate(part.Furniture, false, out var tip);

        return _upgradeBlocks[configId] = (block, GameNames.NonEmpty(tip));
    }

    /// <summary>
    /// The upgrade parts, ammo and fuel the defenses here take, with how many the home has. An item repairs take too is
    /// already in the materials.
    /// </summary>
    private Dictionary<int, Material> ReadOthers(ConfigManager config, Dictionary<int, DefenseKind> kinds, Dictionary<int, Material> materials, IconIndex icons)
    {
        var others = new Dictionary<int, Material>();

        foreach (var kind in kinds.Values)
        {
            foreach (var itemId in kind.Parts?.Keys ?? Enumerable.Empty<int>())
            {
                if (!materials.ContainsKey(itemId) && !others.ContainsKey(itemId)) others[itemId] = Other(config, itemId, icons, () => TowerRepairMaterial.CountAvailable(itemId));
            }
        }

        foreach (var (itemId, device) in _deviceOfSupply)
        {
            if (!materials.ContainsKey(itemId) && !others.ContainsKey(itemId)) others[itemId] = Other(config, itemId, icons, () => GameTowers.CountHave(device));
        }

        return others;
    }

    private Material Other(ConfigManager config, int itemId, IconIndex icons, Func<int> count)
    {
        var item = ItemOf(config, itemId, icons);

        if (!_otherStock.TryGetValue(itemId, out var stock)) _otherStock[itemId] = stock = CountOrNone(count);

        return new Material(item.Name, item.Icon, stock);
    }

    /// <summary>An item that cannot be counted reads as none, which turns its buttons off rather than promising a job the game may refuse.</summary>
    private int CountOrNone(Func<int> count)
    {
        try
        {
            return count();
        }
        catch (Exception ex)
        {
            ReportOnce("stock count", ex);

            return 0;
        }
    }

    /// <summary>
    /// The yard squares a defense covers, the one it was placed on first, from InstallPlanManager.GetFurnitureCoveredCells
    /// (the game finds a defense's area on the ground with it). Null for a defense on one square: the panel puts that
    /// one on the square nearest it. The game works them out from the slot the defense was put in, which changes only
    /// when the defense is moved, and a move changes where it stands too, so they are read again only then.
    /// </summary>
    private IReadOnlyList<string>? CoveredSquares(InstallPlanManager? plans, DefensePart part, Spot position)
    {
        if (plans == null) return null;

        if (part.Squares.TryGet(position, out var kept)) return kept;

        try
        {
            var cells = _cells ??= new Il2CppSystem.Collections.Generic.List<string>();

            if (!plans.GetFurnitureCoveredCells(part.Furniture, cells) || cells.Count < 2) return part.Squares.Keep(position, null);

            var names = new string[cells.Count];

            for (var i = 0; i < cells.Count; i++) names[i] = cells[i];

            return part.Squares.Keep(position, names);
        }
        catch (Exception ex)
        {
            ReportOnce("covered squares", ex);

            return null;
        }
    }

    /// <summary>
    /// A furniture type's name, icon, power and the actions behind its Repair and Remove buttons, read once per table,
    /// language and icon set. Null, and kept as null, for a row that is not a defense.
    /// </summary>
    private FurnitureFacts? FactsOf(ConfigManager config, int configId, IconIndex icons)
    {
        if (_furniture.TryGet(configId, out var known)) return known;

        var row = FurnitureRow(config, configId);

        if (row == null || row.SlotType != DefenseSlot) return _furniture.Add(configId, null);

        var repairFunc = Contains(row.FurnitureFunc, RepairFunc) ? FurnitureFunc(config, RepairFunc) : null;
        var reloadFunc = Contains(row.FurnitureFunc, ReloadFunc) ? FurnitureFunc(config, ReloadFunc) : null;
        var upgradeFunc = Contains(row.FurnitureFunc, UpgradeFunc) ? FurnitureFunc(config, UpgradeFunc) : null;
        var removeFunc = FurnitureFunc(config, First(row.RemoveFunc) ?? DefaultRemoveFunc);

        return _furniture.Add(configId, new FurnitureFacts(
            NameOf(config, row, configId),
            icons.Resolve(row.ICON),
            row.IsElectrical,
            repairFunc != null,
            repairFunc?.ConditionSetId ?? 0,
            new JobActions(First(repairFunc?.ActionIds) ?? DefaultRepairAction, First(removeFunc?.ActionIds) ?? DefaultRemoveAction, First(reloadFunc?.ActionIds), First(upgradeFunc?.ActionIds)),
            reloadFunc?.ConditionSetId ?? 0));
    }

    /// <summary>The furniture table's row, read the way the game's lookup reads it, without its error line for a missing id.</summary>
    internal static Config_Furniture? FurnitureRow(ConfigManager config, int configId)
    {
        var rows = config._Config_Furniture_Dict;

        return rows != null && rows.TryGetValue(configId, out var row) ? row : null;
    }

    private static Config_FurnitureFunc? FurnitureFunc(ConfigManager config, int funcId)
    {
        var funcs = config._Config_FurnitureFunc_Dict;

        return funcs != null && funcs.TryGetValue(funcId, out var func) ? func : null;
    }

    /// <summary>The defense's name in the player's language, falling back to the table's own text, then to its furniture id.</summary>
    internal static string NameOf(ConfigManager config, Config_Furniture row, int configId) =>
        GameNames.Translate(config, row.Name) ?? GameNames.NonEmpty(row.Name_Local) ?? GameNames.NonEmpty(row.Name) ?? $"Defense {configId}";

    /// <summary>
    /// The switch as the game has it and whether the game counts the defense as working. A read that throws shows the
    /// defense as switched off and not working, so the panel offers its settings but never claims the mod runs it.
    /// </summary>
    private DefensePower ReadPower(DefensePart part, DefenseState state, PowerManager? power)
    {
        try
        {
            return DefensePower.Of(power?.IsConsumerOn(part.Id) ?? false, state.IsOperational);
        }
        catch (Exception ex)
        {
            ReportOnce("power state", ex);

            return DefensePower.Of(isOn: false, isOperational: false);
        }
    }

    /// <summary>
    /// Which jobs of the defense are lined up. Most defenses have no job at all, so that is asked
    /// first. The game files a removal under its own id or the one it maps it to for the time of day, so either counts.
    /// </summary>
    private (bool Repair, bool Removal, bool Reload, bool Upgrade) ReadQueued(ActionManager actions, long roleId, long defenseId, FurnitureFacts facts)
    {
        if (!HasJobFor(actions, roleId, defenseId)) return default;

        var removeAction = facts.Actions.Remove;
        var mapped = ActionManager.MapDemolishActionByWorldState(removeAction);
        var isRemovalQueued = HasJob(actions, roleId, removeAction, defenseId) || (mapped != removeAction && HasJob(actions, roleId, mapped, defenseId));

        return (
            HasJob(actions, roleId, facts.Actions.Repair, defenseId),
            isRemovalQueued,
            facts.Actions.Reload is { } reload && HasJob(actions, roleId, reload, defenseId),
            facts.Actions.Upgrade is { } upgrade && HasJob(actions, roleId, upgrade, defenseId));
    }

    /// <summary>The character's jobs, read once so the defenses and plans below need no game call each.</summary>
    private void ReadJobs(ActionManager actions, LeadingRole role)
    {
        try
        {
            _jobs.Read(actions, role);
            _hasJobs = true;
        }
        catch (Exception ex)
        {
            _hasJobs = false;
            ReportOnce("job queue", ex);
        }
    }

    private bool HasJobFor(ActionManager actions, long roleId, long target) => _hasJobs ? _jobs.HasTarget(target) : actions.HasActionWithTarget(roleId, target);

    private bool HasJob(ActionManager actions, long roleId, int action, long target) => _hasJobs ? _jobs.Has(action, target) : actions.HasActionInQueue(roleId, action, target);

    /// <summary>
    /// What a full repair costs now and the game's reason for refusing it, null when it would allow it. A cost or a
    /// check that cannot be read blocks the repair rather than letting it through on a guess.
    /// </summary>
    private (IReadOnlyDictionary<int, int> Cost, string? BlockedReason) ReadRepair(DefensePart part, ConfigManager config, ConditionSetManager conditions, FurnitureFacts facts, DefenseState state)
    {
        if (!facts.HasRepair) return (NoCost, NoRepair);

        var cost = ReadCost(part, state.Max - state.Current, state.Max);

        if (cost == null) return (NoCost, CostUnreadable);

        return (cost, WhyRepairRefused(config, conditions, facts.RepairConditionSetId, part.Id));
    }

    /// <summary>
    /// The cost the repair action itself charges (TowerRepairMaterial.BuildCost). The game answers null when the repair
    /// takes no material, so that reads as free; zero counts are dropped. When repairs take the repair part, the game
    /// works the cost out from the durability missing and the type's durability per part alone, so a defense keeps its
    /// cost until one of those changes. Without the repair part the cost depends on the defense's device, and is read
    /// every time.
    /// </summary>
    private IReadOnlyDictionary<int, int>? ReadCost(DefensePart part, int missing, int max)
    {
        try
        {
            var partItemId = _partItemId ??= TowerRepairMaterial.PartItemId;

            if (partItemId <= 0) return BuildCost(part, missing, max);

            var key = (missing, max, partItemId, HpPerUnit(part.ConfigId));

            return part.Cost.TryGet(key, out var kept) ? kept : part.Cost.Keep(key, BuildCost(part, missing, max));
        }
        catch (Exception ex)
        {
            ReportOnce("repair cost", ex);

            return null;
        }
    }

    private IReadOnlyDictionary<int, int> BuildCost(DefensePart part, int missing, int max)
    {
        var built = TowerRepairMaterial.BuildCost(part.ConfigId, part.Device, missing, max);

        if (built == null) return NoCost;

        var cost = new Dictionary<int, int>();

        foreach (var itemId in built.Keys)
        {
            var count = built[itemId];

            if (count > 0) cost[itemId] = count;
        }

        return cost;
    }

    /// <summary>A type's durability per repair part, which a winter save raises with the character's repair skill.</summary>
    private float HpPerUnit(int configId)
    {
        if (_hpPerUnit.TryGetValue(configId, out var known)) return known;

        return _hpPerUnit[configId] = TowerRepairMaterial.GetEffectiveHpPerUnit(configId);
    }

    /// <summary>Why the game won't let this defense be reloaded, asked again only every few seconds: a base has many towers.</summary>
    private string? WhyReloadRefused(ConfigManager config, ConditionSetManager conditions, int conditionSetId, long defenseId)
    {
        if (_reloadBlocks.TryGetValue(defenseId, out var known)) return known;

        return _reloadBlocks[defenseId] = WhyRepairRefused(config, conditions, conditionSetId, defenseId);
    }

    /// <summary>
    /// The condition set behind the Repair button, run the way the game's action check runs it: CheckConditionSet
    /// decides, and CheckFurnitureFuncCondition only supplies the line to show. The flag in that second call's result
    /// read as "blocked" on every repair (Il2CppInterop misreads a bool field of a generic struct), so it is never
    /// used; a block without a line comes back as an empty reason.
    /// </summary>
    private string? WhyRepairRefused(ConfigManager config, ConditionSetManager conditions, int conditionSetId, long defenseId)
    {
        if (conditionSetId <= 0) return null;

        try
        {
            if (conditions.CheckConditionSet(conditionSetId, defenseId, false)) return null;

            var reason = conditions.CheckFurnitureFuncCondition(conditionSetId, defenseId).Item2;

            return GameNames.Translate(config, reason) ?? GameNames.NonEmpty(reason) ?? "";
        }
        catch (Exception ex)
        {
            ReportOnce("repair check", ex);

            return CheckFailed;
        }
    }

    /// <summary>
    /// The character's stamina, read the way the game's condition check reads it (ConditionSetManager.c:935-990), and
    /// the least stamina the repair's condition set lets a repair start with. Null when either cannot be read, so only
    /// the game's check applies.
    /// </summary>
    private RepairStamina? ReadStamina(ConfigManager config, LeadingRole role)
    {
        try
        {
            var neededToStart = _staminaRule ??= ReadStaminaRule(config);
            var attributes = AgentTools.GetAgentComponent<AttributeComponent>(role);

            if (neededToStart <= 0 || attributes == null) return null;

            var have = attributes.IsSingle(AttrName.Stamina) ? attributes.GetTotalValue_Float(AttrName.Stamina) : attributes.GetTotalValue_Int(AttrName.Stamina);

            return new RepairStamina(have, neededToStart);
        }
        catch (Exception ex)
        {
            ReportOnce("stamina", ex);

            return null;
        }
    }

    /// <summary>The repair's stamina rule from the tables, 0 when it has none. Kept with the other table reads.</summary>
    private static int ReadStaminaRule(ConfigManager config)
    {
        var conditionSetId = FurnitureFunc(config, RepairFunc)?.ConditionSetId ?? 0;
        var conditionSets = config._Config_ConditionSet_Dict;

        return conditionSetId > 0 && conditionSets != null && conditionSets.TryGetValue(conditionSetId, out var conditionSet) ? StaminaRule(conditionSet) : 0;
    }

    /// <summary>The stamina the condition set asks for before a repair starts; it is a minimum, not what the repair spends.</summary>
    private static int StaminaRule(Config_ConditionSet? conditionSet)
    {
        var keys = conditionSet?.AttriKey;
        var numbers = conditionSet?.Number;

        for (var i = 0; keys != null && numbers != null && i < keys.Count && i < numbers.Count; i++)
        {
            if (keys[i] == (int)AttrName.Stamina) return numbers[i];
        }

        return 0;
    }

    /// <summary>The materials the defenses' repairs use, with what the game counts as available for a tower repair.</summary>
    private Dictionary<int, Material> ReadMaterials(ConfigManager config, List<Defense> defenses, IconIndex icons)
    {
        var materials = new Dictionary<int, Material>();

        for (var i = 0; i < defenses.Count; i++)
        {
            foreach (var itemId in defenses[i].Cost.Keys)
            {
                if (materials.ContainsKey(itemId)) continue;

                var item = ItemOf(config, itemId, icons);

                materials[itemId] = new Material(item.Name, item.Icon, TowerRepairMaterial.CountAvailable(itemId));
            }
        }

        return materials;
    }

    /// <summary>A material's name and icon, read once per table, language and icon set; only its stock is read every time.</summary>
    private ItemFacts ItemOf(ConfigManager config, int itemId, IconIndex icons)
    {
        if (_items.TryGet(itemId, out var known) && known != null) return known;

        var items = config._Config_Item_Dict;
        var item = items != null && items.TryGetValue(itemId, out var found) ? found : null;
        var name = GameNames.ItemName(config, item);
        var facts = new ItemFacts(name ?? $"Item {itemId}", icons.Resolve(GameNames.NonEmpty(item?.WebIcon) ?? GameNames.NonEmpty(item?.Icon)));

        _items.Add(itemId, facts);

        return facts;
    }

    /// <summary>
    /// What starting the batch does to the character's queue. The game's start (ActionCacheComponent.DoActionCache)
    /// clears the character's actions first only in the Default action mode; in Queue mode, which the game sets after
    /// the prologue, the batch joins the end of the queue. A mode that cannot be read counts as Default, the one that
    /// can lose something.
    /// </summary>
    private static QueueOnStart ReadQueueOnStart(LeadingRole role, ActionManager actions)
    {
        var mode = AgentTools.GetAgentComponent<ActionCacheComponent>(role)?.Mode ?? ActionMode.Default;

        var hasPlayerActions = actions.HasManualActionInQueue(role.InstanceId);

        if (mode == ActionMode.Queue) return hasPlayerActions ? QueueOnStart.AppendsBehindPlayerActions : QueueOnStart.Appends;

        return hasPlayerActions ? QueueOnStart.ReplacesPlayerActions : QueueOnStart.ReplacesOwnActions;
    }

    /// <summary>The defenses are on the home map, so a failed check counts as away and lines nothing up.</summary>
    private bool IsHome(AgentManager agents)
    {
        try
        {
            return agents.IsHomeMap(ExploreSearchStateManager.GetCurrentMapId());
        }
        catch (Exception ex)
        {
            ReportOnce("home check", ex);

            return false;
        }
    }

    /// <summary>An agent with no position stands at the origin: the walk order is then only a guess, never a refusal.</summary>
    private static Spot PositionOf(BaseAgent agent)
    {
        var transform = AgentTools.GetAgentComponent<TransformComponent>(agent);

        if (transform == null) return new Spot(0, 0, 0);

        var position = transform.Position;

        return new Spot(position.x, position.y, position.z);
    }

    /// <summary>The panel reads every second, so the count is only logged when it changes.</summary>
    private void LogDefenseCount(int count)
    {
        if (count == _loggedDefenseCount) return;

        _loggedDefenseCount = count;
        _log($"{count} outdoor defenses at home");
    }

    private void ClearLine(LeadingRole role)
    {
        try
        {
            role.ClearLeadingRoleActionCache();
        }
        catch (Exception ex)
        {
            ReportOnce("clear line", ex);
        }
    }

    private static int? First(Il2CppInts? ids) => ids != null && ids.Count > 0 ? ids[0] : null;

    private static bool Contains(Il2CppInts? ids, int wanted)
    {
        for (var i = 0; ids != null && i < ids.Count; i++)
        {
            if (ids[i] == wanted) return true;
        }

        return false;
    }

    private void ReportOnce(string operation, Exception ex)
    {
        if (_reportedFailures.Add(operation)) _log($"{operation} failed (each kind reported once): {ex}");
    }
}
