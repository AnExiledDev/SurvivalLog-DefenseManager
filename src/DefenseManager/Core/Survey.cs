using System.Collections.Generic;

namespace DefenseManager.Core;

/// <summary>A repair material: its name, its picture (page-relative path or null) and how many the player has.</summary>
public sealed record Material(string Name, string? Icon, int Stock);

/// <summary>
/// The character's stamina and the least the game lets a repair start with. What a repair then spends varies and is
/// not in the game's tables, so only the starting minimum is checked; a queued repair that later finds too little
/// stamina is refused by the game itself.
/// </summary>
public sealed record RepairStamina(float Have, int NeededToStart);

/// <summary>
/// Everything one press decides from: the home's outdoor defenses, where the character stands, the materials their
/// repairs use, what starting a batch does to the character's queue, whether a zombie wave has defenses locked,
/// whether the character is at home where the defenses are, their stamina (null when it could not be read), and
/// whether the game is showing Chinese, which the words the press ends with follow, and the yard's grid of defense
/// squares (null when it could not be read), the defense packages waiting to be installed, and whether an install is
/// already under way (the game runs one at a time). SurvivalPoints and DefenseLevel are what buying a yard square is
/// judged on, null when they could not be read; Plans are the installs and moves waiting in the game's plan queue.
/// Kinds is what each type of defense here does and upgrades to, by furniture id. Others are the items that are no repair
/// material but go into an upgrade or a reload.
/// </summary>
public sealed record Survey(
    IReadOnlyList<Defense> Defenses,
    Spot Character,
    IReadOnlyDictionary<int, Material> Materials,
    QueueOnStart QueueOnStart,
    bool IsWaveLocked,
    bool IsHome,
    RepairStamina? Stamina = null,
    bool IsChinese = false,
    Yard? Yard = null,
    IReadOnlyList<DefensePackage>? Packages = null,
    bool IsInstalling = false,
    int? SurvivalPoints = null,
    int? DefenseLevel = null,
    IReadOnlyList<QueuedPlan>? Plans = null,
    IReadOnlyDictionary<int, DefenseKind>? Kinds = null,
    IReadOnlyDictionary<int, Material>? Others = null)
{
    /// <summary>A material the game did not describe is still named, so a message never shows a bare id alone.</summary>
    public string MaterialName(int itemId) => ItemOf(itemId) is { } material ? material.Name : Texts.UnnamedItem.Say(IsChinese, itemId);

    /// <summary>A material the game did not describe counts as none in stock, so no repair is promised on it.</summary>
    public int Stock(int itemId) => ItemOf(itemId)?.Stock ?? 0;

    public Material? ItemOf(int itemId)
    {
        if (Materials.TryGetValue(itemId, out var material)) return material;

        return Others != null && Others.TryGetValue(itemId, out var other) ? other : null;
    }

    public DefenseKind? KindOf(Defense defense) => Kinds != null && Kinds.TryGetValue(defense.ConfigId, out var kind) ? kind : null;
}

/// <summary>
/// One kind of defense the player has packed and could install: its furniture id, name and picture, the ids of its
/// packages lying in the yard's package spots, and how many more wait in Package Bank (0 without that mod).
/// </summary>
public sealed record DefensePackage(int ConfigId, string Name, string? Icon, IReadOnlyList<long> YardBags, int Banked)
{
    public int Count => YardBags.Count + Banked;
}

/// <summary>The two kinds of plan the game's Layout screen queues: a packed defense to install, a standing one to move.</summary>
public enum PlanKind
{
    Install,
    Move,
}

/// <summary>
/// One plan in the game's plan queue: its kind, the id the game keys it by (the package for an install, the defense
/// for a move), the yard square it is headed for, and the defense's name and picture.
/// </summary>
public sealed record QueuedPlan(PlanKind Kind, long Id, string Square, string Name, string? Icon);

/// <summary>The game's defenses for one press, or why they could not be read.</summary>
public abstract record DefenseRead
{
    private DefenseRead()
    {
    }

    public sealed record Ready(Survey Survey) : DefenseRead;

    public sealed record NotReady(string Reason) : DefenseRead;

    /// <summary>There is no game to manage: the title screen, a save still loading, or the prologue.</summary>
    public sealed record NoGame : DefenseRead;
}

/// <summary>What starting the lined-up actions does to the character's action queue.</summary>
public enum QueueOnStart
{
    /// <summary>The repairs or removals join the end of the queue and everything already in it stays.</summary>
    Appends,

    /// <summary>
    /// The repairs or removals join the end of the queue, behind actions the player queued. Those may change the
    /// character's stamina before any repair starts, so stamina at the press says nothing about the first repair.
    /// </summary>
    AppendsBehindPlayerActions,

    /// <summary>The queue is replaced, but it holds nothing the player queued: only what the character chose to do itself.</summary>
    ReplacesOwnActions,

    /// <summary>The queue is replaced and actions the player queued would be lost.</summary>
    ReplacesPlayerActions,
}
