using DefenseManager.Core;

namespace DefenseManager.Tests;

/// <summary>
/// The game as far as a defense press can tell: the home's defenses, the player's materials, the jobs the character
/// has lined up and its action queue. Like the game, lining up a repair is never refused for want of materials or by
/// the repair's own check (the game only finds out when the repair's turn comes), so <see cref="FailingRepairs"/> shows
/// a press that queued repairs bound to fail. Starting appends to the queue, as the game does after the prologue; with
/// <see cref="StartClearsQueue"/> it replaces the queue, as the game's default action mode does, so a test can see a
/// press that would have thrown away the character's actions.
/// </summary>
internal sealed class FakeGame : IDefenseGame
{
    public const int Wood = 1;
    public const int Nail = 2;

    /// <summary>What the character is doing before any press, by its own choice. Not a defense job.</summary>
    public static readonly Act Walking = new(null, -1);

    /// <summary>An action the player queued (eating). Not a defense job.</summary>
    public static readonly Act Eating = new(null, -2);

    /// <summary>The title screen, a loading save or the prologue: there is no game to manage.</summary>
    public bool IsNoGame { get; set; }

    public string? NotReadyReason { get; set; }

    public bool IsWaveLocked { get; set; }

    public bool IsHome { get; set; } = true;

    /// <summary>The game's language is Chinese.</summary>
    public bool IsChinese { get; set; }

    public bool StartClearsQueue { get; set; }

    /// <summary>The game's queue refuses everything, as it does for an action id it does not know.</summary>
    public bool RefusesToQueue { get; set; }

    /// <summary>Defenses the game's queue refuses one by one.</summary>
    public HashSet<long> Refuses { get; } = new();

    public bool FailsToStart { get; set; }

    /// <summary>The yard grid the read hands out, none by default.</summary>
    public Yard? Yard { get; set; }

    public Spot Character { get; set; }

    /// <summary>The defense packages the read hands out, none by default.</summary>
    public List<DefensePackage> Packages { get; } = new();

    public bool IsInstalling { get; set; }

    /// <summary>What Package Bank answers the next take-out: a new package id, or one of the BankTakeOut answers.</summary>
    public long BankAnswer { get; set; } = 900;

    /// <summary>The game's install refuses everything, as it does for a square its own checks turn down.</summary>
    public bool RefusesInstall { get; set; }

    /// <summary>Every install the game took: the package and the square.</summary>
    public List<(long BagId, string Square)> Installed { get; } = new();

    /// <summary>The player's Survival Points and Defense level; null when the game could not report them.</summary>
    public int? SurvivalPoints { get; set; } = 100;

    public int? DefenseLevel { get; set; } = 1;

    /// <summary>The installs and moves waiting in the game's plan queue.</summary>
    public List<QueuedPlan> Plans { get; } = new();

    /// <summary>The game's purchase, move or cancel refuses everything.</summary>
    public bool RefusesBuy { get; set; }

    public bool RefusesMove { get; set; }

    public bool RefusesCancel { get; set; }

    /// <summary>Every square the game sold, every move it took and every plan it cancelled.</summary>
    public List<string> Bought { get; } = new();

    public List<(long DefenseId, string Square)> Moved { get; } = new();

    public List<(PlanKind Kind, long Id)> Cancelled { get; } = new();

    /// <summary>The furniture ids Package Bank was asked to take out.</summary>
    public List<int> TakenOut { get; } = new();

    /// <summary>The defenses as they stand; their queued flags are ignored, the queue below says what is queued.</summary>
    public List<Defense> Defenses { get; } = new();

    /// <summary>The character's stamina and the least a repair may start with; null when the game could not report it.</summary>
    public RepairStamina? Stamina { get; set; }

    /// <summary>What one repair really spends, which the mod cannot read and which is often less than the starting minimum.</summary>
    public float SpentPerRepair { get; set; }

    /// <summary>Material stock by item id.</summary>
    public Dictionary<int, int> Stock { get; } = new();

    /// <summary>What each type of defense does and upgrades to, by furniture id; none by default, so nothing can be upgraded.</summary>
    public Dictionary<int, DefenseKind> Kinds { get; } = new();

    public List<Act> LinedUp { get; } = new();

    /// <summary>The character's action queue, the running action first.</summary>
    public List<Act> Running { get; private set; } = new() { Walking };

    public IEnumerable<long> Repairing => Running.Where(act => act.Job == Job.Repair).Select(act => act.Target);

    public IEnumerable<long> Reloading => Running.Where(act => act.Job == Job.Reload).Select(act => act.Target);

    public IEnumerable<long> Upgrading => Running.Where(act => act.Job == Job.Upgrade).Select(act => act.Target);

    public IEnumerable<long> Removing => Running.Where(act => act.Job == Job.Remove).Select(act => act.Target);

    /// <summary>
    /// Repairs in the queue the game will refuse when their turn comes: blocked by its own check, or beyond the
    /// starting minimum of stamina or the materials once the repairs ahead of them have spent theirs.
    /// </summary>
    public IEnumerable<long> FailingRepairs
    {
        get
        {
            var left = new Dictionary<int, int>(Stock);
            var staminaLeft = Stamina?.Have ?? float.PositiveInfinity;
            var neededToStart = Stamina?.NeededToStart ?? 0;

            foreach (var act in LinedUp.Concat(Running).Where(act => act.Job == Job.Repair))
            {
                var defense = Defenses.Single(candidate => candidate.Id == act.Target);
                var isAffordable = defense.Cost.All(entry => left.GetValueOrDefault(entry.Key) >= entry.Value);

                if (defense.RepairBlockedReason is not null || !isAffordable || staminaLeft < neededToStart)
                {
                    yield return defense.Id;
                    continue;
                }

                foreach (var (itemId, count) in defense.Cost) left[itemId] = left.GetValueOrDefault(itemId) - count;

                staminaLeft -= SpentPerRepair;
            }
        }
    }

    /// <summary>A defense halfway repaired unless told otherwise, standing on the x axis.</summary>
    public static Defense Def(long id, double x = 0, double z = 0, int cur = 50, int max = 100, bool broken = false, string? blocked = null, IReadOnlyDictionary<int, int>? cost = null, string? name = null) =>
        new(id, 36001, name ?? $"Defense {id}", null, cur, max, broken, new Spot(x, 0, z), cost ?? Cost(), blocked, IsRepairQueued: false, IsRemovalQueued: false);

    /// <summary>A gun that takes nails, missing <paramref name="needed"/> of them.</summary>
    public static Defense Gun(long id, double x = 0, int needed = 5, string? blocked = null, int item = Nail) =>
        Def(id, x: x, cur: 100, name: $"Gun {id}") with { Supply = new Supply(item, 20 - needed, 20, needed, BlockedReason: blocked) };

    /// <summary>What a type that upgrades to "Big wall" looks like.</summary>
    public static DefenseKind Upgradable(IReadOnlyDictionary<int, int>? parts = null, string? blocked = null) =>
        new(36001, 1, new[] { new Stat("damage", 12) }, new NextLevel("Big wall", null, new[] { new Stat("damage", 18) }), parts ?? Cost((Wood, 4)), blocked);

    public static IReadOnlyDictionary<int, int> Cost(params (int ItemId, int Count)[] items) => items.ToDictionary(item => item.ItemId, item => item.Count);

    public static string NameOf(int itemId) => itemId switch
    {
        Wood => "Wood",
        Nail => "Nail",
        _ => $"Item {itemId}",
    };

    public DefenseRead Read()
    {
        if (IsNoGame) return new DefenseRead.NoGame();
        if (NotReadyReason is { } reason) return new DefenseRead.NotReady(reason);

        var queue = LinedUp.Concat(Running).ToList();
        var defenses = Defenses.Select(defense => defense with { IsRepairQueued = queue.Contains(new Act(Job.Repair, defense.Id)), IsRemovalQueued = queue.Contains(new Act(Job.Remove, defense.Id)), IsUpgradeQueued = queue.Contains(new Act(Job.Upgrade, defense.Id)), Supply = defense.Supply is { } supply ? supply with { IsReloadQueued = queue.Contains(new Act(Job.Reload, defense.Id)) } : null }).ToList();
        var materials = Stock.ToDictionary(entry => entry.Key, entry => new Material(NameOf(entry.Key), null, entry.Value));

        return new DefenseRead.Ready(new Survey(defenses, Character, materials, WhatStartDoes(), IsWaveLocked, IsHome, Stamina, IsChinese, Yard, Packages.ToList(), IsInstalling, SurvivalPoints, DefenseLevel, Plans.ToList(), Kinds));
    }

    /// <summary>Like the game's queue, this takes any job it is handed, whatever the materials or the repair check say.</summary>
    public bool TryQueue(Job job, long defenseId)
    {
        if (RefusesToQueue || Refuses.Contains(defenseId)) return false;

        LinedUp.Add(new Act(job, defenseId));

        return true;
    }

    public bool TryStart()
    {
        if (FailsToStart) return false;

        if (StartClearsQueue) Running = LinedUp.ToList();
        else Running.AddRange(LinedUp);

        LinedUp.Clear();

        return true;
    }

    public long TakeOutOfBank(int configId)
    {
        TakenOut.Add(configId);

        return BankAnswer;
    }

    public bool TryInstall(long bagId, string square)
    {
        if (RefusesInstall) return false;

        Installed.Add((bagId, square));

        return true;
    }

    public bool TryBuy(string square)
    {
        if (RefusesBuy) return false;

        Bought.Add(square);

        return true;
    }

    public bool TryMove(long defenseId, string square)
    {
        if (RefusesMove) return false;

        Moved.Add((defenseId, square));

        return true;
    }

    public bool TryCancel(PlanKind kind, long id)
    {
        if (RefusesCancel) return false;

        Cancelled.Add((kind, id));

        return true;
    }

    private QueueOnStart WhatStartDoes()
    {
        var hasPlayerActions = Running.Any(act => act != Walking);

        if (!StartClearsQueue) return hasPlayerActions ? QueueOnStart.AppendsBehindPlayerActions : QueueOnStart.Appends;

        return hasPlayerActions ? QueueOnStart.ReplacesPlayerActions : QueueOnStart.ReplacesOwnActions;
    }
}

/// <summary>One entry in the character's queue: a defense job and its target, or (Job null) anything else.</summary>
internal readonly record struct Act(Job? Job, long Target);
