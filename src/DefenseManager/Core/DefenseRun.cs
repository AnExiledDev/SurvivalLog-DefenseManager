using System;
using System.Collections.Generic;
using System.Linq;

namespace DefenseManager.Core;

/// <summary>
/// The panel's buttons. Each reads the game once, decides everything from that read, and only then lines up real
/// jobs, the same ones the defense's own menu queues. Nothing but a reload is lined up during a zombie wave, and nothing away
/// from home, or when starting would throw away actions the player queued; a repair is only lined up when the game's
/// own check allows it, the character has the stamina to start one, and the materials left after earlier repairs
/// cover it.
/// </summary>
public static class DefenseRun
{
    public static DefenseOutcome RepairAll(IDefenseGame game) => WithSurvey(game, survey => RepairAll(game, survey, survey.Defenses));

    /// <summary>
    /// Repair all, for the defenses standing in one row of the yard grid. A defense that covers squares in more than one
    /// row is in each of them. Without a grid no defense is in a row.
    /// </summary>
    public static DefenseOutcome RepairRow(IDefenseGame game, int row) =>
        WithSurvey(game, survey => RepairAll(game, survey, survey.Defenses.Where(defense => IsInRow(survey.Yard, defense, row))));

    private static bool IsInRow(Yard? yard, Defense defense, int row) => yard != null && yard.SquaresOf(defense).Any(square => yard.PlaceOf(square).Row == row);

    public static DefenseOutcome ClearBroken(IDefenseGame game) => WithSurvey(game, survey => ClearBroken(game, survey));

    public static DefenseOutcome Repair(IDefenseGame game, long defenseId) => WithSurvey(game, survey => Repair(game, survey, defenseId));

    public static DefenseOutcome Remove(IDefenseGame game, long defenseId) => WithSurvey(game, survey => Remove(game, survey, defenseId));

    /// <summary>Fills one defense up. The game lets the player do this in the middle of a wave, so it is never locked.</summary>
    public static DefenseOutcome Reload(IDefenseGame game, long defenseId) => WithSurvey(game, survey => Reload(game, survey, defenseId), isAllowedInWave: true);

    /// <summary>Fills up every defense that has room, nearest first, for as long as the home has what they take.</summary>
    public static DefenseOutcome ReloadAll(IDefenseGame game) => WithSurvey(game, survey => ReloadAll(game, survey), isAllowedInWave: true);

    public static DefenseOutcome Upgrade(IDefenseGame game, long defenseId) => WithSurvey(game, survey => Upgrade(game, survey, defenseId));

    /// <summary>
    /// Installs a packed defense on an owned, empty yard square. A package lying in the yard is used first; only when
    /// there is none is one taken out of Package Bank. The game's install checks then run as if the player had
    /// picked the square in Layout.
    /// </summary>
    public static DefenseOutcome Install(IDefenseGame game, string square, int configId) => WithSurvey(game, survey => Install(game, survey, square, configId));

    /// <summary>Buys a yard square with Survival Points, after the checks the game's purchase makes, so a refusal has its reason.</summary>
    public static DefenseOutcome Buy(IDefenseGame game, string squareName) => WithSurvey(game, survey => Buy(game, survey, squareName));

    /// <summary>
    /// Moves a standing defense to another owned yard square, as Layout does. The game decides what happens when a
    /// defense already stands there and shows its own reason when it refuses.
    /// </summary>
    public static DefenseOutcome Move(IDefenseGame game, long defenseId, string squareName) => WithSurvey(game, survey => Move(game, survey, defenseId, squareName));

    /// <summary>
    /// Takes a planned install or move out of the game's plan queue. Allowed during waves and away from home, like
    /// cancelling an action in the game: it only ever stops work.
    /// </summary>
    public static DefenseOutcome Cancel(IDefenseGame game, PlanKind kind, long id)
    {
        var read = game.Read();

        if (read is DefenseRead.NoGame) return new DefenseOutcome.NoGame();
        if (read is DefenseRead.NotReady notReady) return new DefenseOutcome.NotReady(notReady.Reason);
        if (read is not DefenseRead.Ready ready) throw new InvalidOperationException("unknown defense read " + read);

        var plan = ready.Survey.Plans?.FirstOrDefault(candidate => candidate.Kind == kind && candidate.Id == id);

        if (plan is null) return new DefenseOutcome.PlanGone();

        return game.TryCancel(kind, id) ? new DefenseOutcome.Cancelled(plan.Name) : new DefenseOutcome.NotCancelled(plan.Name);
    }

    /// <summary>Whether a square can take a new defense from the panel: the player owns it and no defense covers it.</summary>
    public static bool IsOpenSquare(Survey survey, YardSquare square) =>
        square.IsOwned && survey.Yard is { } yard && !survey.Defenses.Any(defense => yard.SquaresOf(defense).Contains(square));

    private static DefenseOutcome WithSurvey(IDefenseGame game, Func<Survey, DefenseOutcome> press, bool isAllowedInWave = false)
    {
        var read = game.Read();

        return read switch
        {
            DefenseRead.NoGame => new DefenseOutcome.NoGame(),
            DefenseRead.NotReady notReady => new DefenseOutcome.NotReady(notReady.Reason),
            DefenseRead.Ready { Survey.IsWaveLocked: true } when !isAllowedInWave => new DefenseOutcome.WaveLocked(),
            DefenseRead.Ready { Survey.IsHome: false } => new DefenseOutcome.AwayFromHome(),
            DefenseRead.Ready ready => press(ready.Survey),
            _ => throw new InvalidOperationException("unknown defense read " + read),
        };
    }

    /// <summary>
    /// Repairs every damaged defense the materials cover, walking nearest-next from the character so the round does
    /// not zigzag. A defense the materials left cannot cover is skipped and the walk goes on to the next nearest one
    /// they can, so one costly repair does not hold back the cheap ones behind it.
    /// </summary>
    private static DefenseOutcome RepairAll(IDefenseGame game, Survey survey, IEnumerable<Defense> defenses)
    {
        var damaged = defenses.Where(defense => defense.IsDamaged).ToList();

        if (damaged.Count == 0) return new DefenseOutcome.NothingToDo(Job.Repair);

        var alreadyQueued = damaged.Count(defense => defense.IsRepairQueued || defense.IsUpgradeQueued);
        var beingRemoved = damaged.Count(defense => defense.IsRemovalQueued && !defense.IsRepairQueued && !defense.IsUpgradeQueued);
        var candidates = damaged.Where(defense => !defense.IsRepairQueued && !defense.IsRemovalQueued && !defense.IsUpgradeQueued);
        var plan = new RepairPlan(survey);
        var round = WalkOrder.Visit(survey.Character, candidates, plan.TryTake);

        if (round.Count == 0) return new DefenseOutcome.Repaired(plan.Tally(0, alreadyQueued, beingRemoved, 0));
        // Actions the player queued are never traded for repairs, so this is checked before anything is lined up.
        if (survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        var (queued, refused) = QueueAll(game, Job.Repair, round);
        var done = new DefenseOutcome.Repaired(plan.Tally(queued, alreadyQueued, beingRemoved, refused));

        return Start(game, Job.Repair, queued, done);
    }

    /// <summary>
    /// Takes down every broken defense, nearest-next from the character. One queued for repair is kept: the player
    /// chose to fix it, and taking it down would throw that repair's materials away.
    /// </summary>
    private static DefenseOutcome ClearBroken(IDefenseGame game, Survey survey)
    {
        var broken = survey.Defenses.Where(defense => defense.IsBroken).ToList();

        if (broken.Count == 0) return new DefenseOutcome.NothingToDo(Job.Remove);

        var verdicts = broken.Select(defense => (Defense: defense, Verdict: RemoveCheck.Judge(defense))).ToList();
        var alreadyQueued = verdicts.Count(judged => judged.Verdict is RemoveVerdict.AlreadyQueued);
        var beingRepaired = verdicts.Count(judged => judged.Verdict is RemoveVerdict.QueuedForRepair);
        var beingUpgraded = verdicts.Count(judged => judged.Verdict is RemoveVerdict.QueuedForUpgrade);
        var candidates = verdicts.Where(judged => judged.Verdict is RemoveVerdict.Allowed).Select(judged => judged.Defense).ToList();

        if (candidates.Count == 0) return new DefenseOutcome.Cleared(new ClearTally(0, alreadyQueued, beingRepaired, beingUpgraded, 0));
        if (survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        var round = WalkOrder.Visit(survey.Character, candidates, _ => true);
        var (queued, refused) = QueueAll(game, Job.Remove, round);
        var done = new DefenseOutcome.Cleared(new ClearTally(queued, alreadyQueued, beingRepaired, beingUpgraded, refused));

        return Start(game, Job.Remove, queued, done);
    }

    private static DefenseOutcome Repair(IDefenseGame game, Survey survey, long defenseId)
    {
        var defense = survey.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (defense is null) return new DefenseOutcome.Gone();

        var verdict = RepairCheck.Judge(defense, MaterialBudget.Of(survey), survey);

        if (verdict is not RepairVerdict.Allowed) return new DefenseOutcome.RepairRefused(defense.Name, verdict);
        if (survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        return QueueOne(game, Job.Repair, defense);
    }

    private static DefenseOutcome Remove(IDefenseGame game, Survey survey, long defenseId)
    {
        var defense = survey.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (defense is null) return new DefenseOutcome.Gone();

        var verdict = RemoveCheck.Judge(defense);

        if (verdict is not RemoveVerdict.Allowed) return new DefenseOutcome.RemoveRefused(defense.Name, verdict);
        if (survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        return QueueOne(game, Job.Remove, defense);
    }

    private static DefenseOutcome Reload(IDefenseGame game, Survey survey, long defenseId)
    {
        var defense = survey.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (defense is null) return new DefenseOutcome.Gone();

        var verdict = ReloadCheck.Judge(defense, survey, MaterialBudget.Of(survey).Left);

        if (verdict is not ReloadVerdict.Allowed) return new DefenseOutcome.ReloadRefused(defense.Name, verdict);
        if (survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        return QueueOne(game, Job.Reload, defense);
    }

    private static DefenseOutcome Upgrade(IDefenseGame game, Survey survey, long defenseId)
    {
        var defense = survey.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (defense is null) return new DefenseOutcome.Gone();

        var verdict = UpgradeCheck.Judge(defense, MaterialBudget.Of(survey), survey);

        if (verdict is not UpgradeVerdict.Allowed) return new DefenseOutcome.UpgradeRefused(defense.Name, verdict);
        if (survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        return QueueOne(game, Job.Upgrade, defense);
    }

    private static DefenseOutcome ReloadAll(IDefenseGame game, Survey survey)
    {
        var budget = MaterialBudget.Of(survey);
        var missingItems = new List<string>();
        var alreadyQueued = 0;
        var blocked = 0;
        string? blockedReason = null;

        bool TryTake(Defense defense)
        {
            switch (ReloadCheck.Judge(defense, survey, budget.Left))
            {
                case ReloadVerdict.Allowed:
                    budget.Reserve(defense.Supply!.ItemId, defense.Supply.Needed);

                    return true;
                case ReloadVerdict.NoneLeft none:
                    if (!missingItems.Contains(none.ItemName)) missingItems.Add(none.ItemName);

                    return false;
                case ReloadVerdict.QueuedForUpgrade:
                    blocked++;
                    blockedReason ??= Texts.UpgradeQueuedFirst.Pick(survey.IsChinese);

                    return false;
                case ReloadVerdict.Blocked refused:
                    blocked++;
                    blockedReason ??= refused.Reason;

                    return false;
                default:
                    return false;
            }
        }

        // One coming down is left alone and says nothing: the player already chose to lose it.
        var waiting = survey.Defenses.Where(defense => defense is { Supply.IsFull: false, IsRemovalQueued: false }).ToList();

        if (waiting.Count == 0) return new DefenseOutcome.NothingToDo(Job.Reload);

        alreadyQueued = waiting.Count(defense => defense.Supply!.IsReloadQueued);

        var round = WalkOrder.Visit(survey.Character, waiting.Where(defense => !defense.Supply!.IsReloadQueued), TryTake);

        if (round.Count > 0 && survey.QueueOnStart == QueueOnStart.ReplacesPlayerActions) return new DefenseOutcome.QueueBusy();

        var (queued, refusedByQueue) = QueueAll(game, Job.Reload, round);
        var done = new DefenseOutcome.Reloaded(new ReloadTally(queued, alreadyQueued, missingItems, blocked, blockedReason, refusedByQueue));

        return Start(game, Job.Reload, queued, done);
    }

    private static DefenseOutcome Install(IDefenseGame game, Survey survey, string squareName, int configId)
    {
        var square = survey.Yard?.Squares.FirstOrDefault(candidate => candidate.Name == squareName);

        if (square is null || !IsOpenSquare(survey, square)) return new DefenseOutcome.SquareTaken();

        var package = survey.Packages?.FirstOrDefault(candidate => candidate.ConfigId == configId);

        if (package is null || package.Count == 0) return new DefenseOutcome.NoPackage();
        if (survey.IsInstalling) return new DefenseOutcome.InstallBusy();
        if (package.YardBags.Count > 0) return game.TryInstall(package.YardBags[0], squareName) ? new DefenseOutcome.Installing(package.Name, FromBank: false) : new DefenseOutcome.NotInstalled(package.Name, FromBank: false);

        var bagId = game.TakeOutOfBank(configId);

        if (bagId == BankTakeOut.NoFreeSpot) return new DefenseOutcome.NoFreeSpot(package.Name);
        if (bagId == BankTakeOut.Failed) return new DefenseOutcome.BankFailed(package.Name);

        return game.TryInstall(bagId, squareName) ? new DefenseOutcome.Installing(package.Name, FromBank: true) : new DefenseOutcome.NotInstalled(package.Name, FromBank: true);
    }

    private static DefenseOutcome Buy(IDefenseGame game, Survey survey, string squareName)
    {
        var square = survey.Yard?.Squares.FirstOrDefault(candidate => candidate.Name == squareName);

        if (square is null) return new DefenseOutcome.NotBought();

        var verdict = BuyCheck.Judge(survey, square);

        if (verdict is not BuyVerdict.Allowed) return new DefenseOutcome.BuyRefused(verdict);

        return game.TryBuy(squareName) ? new DefenseOutcome.Bought(square.Price) : new DefenseOutcome.NotBought();
    }

    private static DefenseOutcome Move(IDefenseGame game, Survey survey, long defenseId, string squareName)
    {
        var defense = survey.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (defense is null) return new DefenseOutcome.Gone();

        var square = survey.Yard?.Squares.FirstOrDefault(candidate => candidate.Name == squareName);

        if (square is null || !square.IsOwned) return new DefenseOutcome.NotOwned();
        if (ReferenceEquals(survey.Yard?.AnchorOf(defense), square)) return new DefenseOutcome.SameSquare(defense.Name);
        if (survey.Plans?.Any(plan => plan.Kind == PlanKind.Move && plan.Id == defenseId) == true) return new DefenseOutcome.MoveQueued(defense.Name);

        return game.TryMove(defenseId, squareName) ? new DefenseOutcome.Moving(defense.Name) : new DefenseOutcome.NotMoved(defense.Name);
    }

    private static DefenseOutcome QueueOne(IDefenseGame game, Job job, Defense defense)
    {
        if (!game.TryQueue(job, defense.Id)) return new DefenseOutcome.NotQueued(job, defense.Name);

        return game.TryStart() ? new DefenseOutcome.Queued(job, defense.Name) : new DefenseOutcome.StartFailed(job, 1);
    }

    private static (int Queued, int Refused) QueueAll(IDefenseGame game, Job job, IEnumerable<Defense> round)
    {
        var queued = 0;
        var refused = 0;

        foreach (var defense in round)
        {
            if (game.TryQueue(job, defense.Id)) queued++;
            else refused++;
        }

        return (queued, refused);
    }

    /// <summary>
    /// Starting with nothing lined up does nothing useful: the game logs an error, and when starting replaces the
    /// queue it first cancels whatever the character is doing.
    /// </summary>
    private static DefenseOutcome Start(IDefenseGame game, Job job, int queued, DefenseOutcome done)
    {
        if (queued == 0) return done;

        return game.TryStart() ? done : new DefenseOutcome.StartFailed(job, queued);
    }

    /// <summary>The materials one Repair all may still hand out, and every damaged defense it had to leave and why.</summary>
    private sealed class RepairPlan
    {
        private readonly Survey _survey;
        private readonly MaterialBudget _budget;
        private readonly List<Shortfall> _short = new();
        private int _blocked;
        private string? _blockedReason;

        public RepairPlan(Survey survey)
        {
            _survey = survey;
            _budget = MaterialBudget.Of(survey);
        }

        /// <summary>Takes the defense into the round when the game allows its repair and the materials left cover it, setting them aside.</summary>
        public bool TryTake(Defense defense)
        {
            var verdict = RepairCheck.Judge(defense, _budget, _survey);

            switch (verdict)
            {
                case RepairVerdict.Allowed:
                    _budget.Reserve(defense.Cost);

                    return true;
                case RepairVerdict.Short shortOf:
                    _short.Add(new Shortfall(defense.Name, shortOf.Missing));

                    return false;
                case RepairVerdict.Blocked blocked:
                    _blocked++;
                    _blockedReason ??= blocked.Reason;

                    return false;
                case RepairVerdict.Undamaged or RepairVerdict.AlreadyQueued or RepairVerdict.QueuedForRemoval or RepairVerdict.QueuedForUpgrade:
                    return false;
                default:
                    throw new InvalidOperationException("unknown repair verdict " + verdict);
            }
        }

        public RepairTally Tally(int queued, int alreadyQueued, int beingRemoved, int refused) =>
            new(queued, alreadyQueued, _short, _blocked, _blockedReason, beingRemoved, refused);
    }
}
