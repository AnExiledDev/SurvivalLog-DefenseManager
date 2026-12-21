using System;
using System.Collections.Generic;
using DefenseManager.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInterop.Runtime;
using Il2CppFurnitures = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.Battle.Logic.Furniture>;

namespace DefenseManager.Adapters;

/// <summary>
/// The home's outdoor defenses as the game objects behind them, for the panel's read and the power pass. Each game
/// object handed over through interop is a new wrapper object, and each game call is slow next to a field read, so a
/// defense's objects are kept from one read to the next and only its numbers are read again. The game fills the same
/// list on every read, and the list is walked straight from memory when it is laid out as expected.
/// </summary>
internal sealed class DefenseParts
{
    private readonly Action<string> _log;
    private readonly AgentCache<DefensePart> _cache = new();
    private readonly List<DefensePart> _living = new();
    private Il2CppFurnitures? _found;
    private RawList? _raw;
    private bool _hasLearned;

    public DefenseParts(Action<string> log)
    {
        _log = log;
    }

    /// <summary>
    /// The living defenses at home. The list is filled again by the next read, so it is used before that and not kept.
    /// </summary>
    public List<DefensePart> Read(AgentManager agents, ConfigManager config, GameLoad load)
    {
        var found = _found ??= new Il2CppFurnitures();

        _living.Clear();
        _cache.Begin(load, config.Pointer.ToInt64());
        agents.GetHomeFurnituresBySlotType(GameDefenses.DefenseSlot, found);

        if (TryOpen(found, out var items, out var count))
        {
            for (var i = 0; i < count; i++) Add(RawList.Item(items, i));
        }
        else
        {
            for (var i = 0; i < found.Count; i++) Add(found[i]?.Pointer ?? IntPtr.Zero);
        }

        _cache.End();

        return _living;
    }

    /// <summary>A kept part is checked against the object first: the game hands a removed defense's object to a new one.</summary>
    private void Add(IntPtr pointer)
    {
        if (pointer == IntPtr.Zero) return;

        var address = pointer.ToInt64();
        var part = _cache.Find(address);

        if (part == null || !part.IsSameDefense) part = _cache.Keep(address, new DefensePart(new Furniture(pointer)));

        if (!part.IsDead) _living.Add(part);
    }

    private bool TryOpen(Il2CppFurnitures found, out IntPtr items, out int count)
    {
        items = IntPtr.Zero;
        count = 0;
        Learn(found);

        if (_raw == null) return false;

        if (_raw.TryOpen(found.Pointer, out items, out count)) return true;

        _raw = null;
        _log("could not read the defense list directly, reading it through the game's objects instead (reported once)");

        return false;
    }

    private void Learn(Il2CppFurnitures found)
    {
        if (_hasLearned) return;

        _hasLearned = true;

        try
        {
            _raw = RawList.Learn(IL2CPP.il2cpp_object_get_class(found.Pointer));
        }
        catch (Exception ex)
        {
            _log($"could not learn the defense list's layout, reading it through the game's objects instead: {ex.Message}");

            return;
        }

        if (_raw == null) _log("the defense list is not laid out as expected, reading it through the game's objects instead");
    }
}

/// <summary>
/// One defense's game objects, kept while it is the same defense, with the last answers of the game calls whose
/// inputs are only numbers. The durability, device and position parts are found together the first time the
/// defense has a durability part (the game adds all of a defense's parts when it sets the defense up). The checks
/// for broken and working are asked again only when the durability or the device's working threshold changes, which
/// is all the game's checks read.
/// </summary>
internal sealed class DefensePart
{
    private FurnitureDurabilityComponent? _durability;
    private TowerDeviceComponent? _device;
    private TransformComponent? _transform;
    private readonly Memo<(int Current, int Max, float Threshold), (bool IsBroken, bool IsOperational)> _state = new();

    public DefensePart(Furniture furniture)
    {
        Furniture = furniture;
        Id = furniture._InstanceId_k__BackingField;
        ConfigId = furniture._AgentConfigId_k__BackingField;
    }

    public Furniture Furniture { get; }

    public long Id { get; }

    public int ConfigId { get; }

    public bool IsSameDefense => Furniture._InstanceId_k__BackingField == Id && Furniture._AgentConfigId_k__BackingField == ConfigId;

    public bool IsDead => Furniture._IsDead_k__BackingField;

    /// <summary>The device part, for the repair cost; null for a defense without one. Read after <see cref="TryReadState"/>.</summary>
    public TowerDeviceComponent? Device => _device;

    /// <summary>The yard squares it covers, by where it stood when they were read: they change only when it moves.</summary>
    public Memo<Spot, IReadOnlyList<string>?> Squares { get; } = new();

    /// <summary>The repair cost, by what the game works it out from (see GameDefenses.ReadCost).</summary>
    public Memo<(int Missing, int Max, int PartItemId, float HpPerUnit), IReadOnlyDictionary<int, int>?> Cost { get; } = new();

    /// <summary>
    /// The durability and the game's checks for broken (FurnitureDurabilityComponent.IsBrokenTowerDevice) and
    /// working (TowerDeviceComponent.IsOperational, false without a device). False while it has no durability part.
    /// </summary>
    public bool TryReadState(out DefenseState state)
    {
        state = default;

        if (!FindParts()) return false;

        var durability = _durability!;
        var current = durability._CurrentDurability_k__BackingField;
        var max = durability._MaxDurability_k__BackingField;
        var threshold = _device?._DisableThresholdPercent_k__BackingField ?? 0f;
        var key = (current, max, threshold);

        if (!_state.TryGet(key, out var checks)) checks = _state.Keep(key, (durability.IsBrokenTowerDevice(), _device != null && _device.IsOperational()));

        state = new DefenseState(current, max, checks.IsBroken, checks.IsOperational);

        return true;
    }

    /// <summary>Where it stands now; at the origin without a position part, as the walk order expects.</summary>
    public Spot Position()
    {
        var transform = FindParts() ? _transform : AgentTools.GetAgentComponent<TransformComponent>(Furniture);

        if (transform == null) return new Spot(0, 0, 0);

        var position = transform.Position;

        return new Spot(position.x, position.y, position.z);
    }

    /// <summary>
    /// The parts are kept while the durability part still belongs to this defense. Until it has one, every read asks
    /// again.
    /// </summary>
    private bool FindParts()
    {
        if (_durability != null && _durability._ownerInstanceId_k__BackingField == Id) return true;

        _durability = AgentTools.GetAgentComponent<FurnitureDurabilityComponent>(Furniture);
        _device = null;
        _transform = null;
        _state.Forget();

        if (_durability == null) return false;

        _device = AgentTools.GetAgentComponent<TowerDeviceComponent>(Furniture);
        _transform = AgentTools.GetAgentComponent<TransformComponent>(Furniture);

        return true;
    }
}

/// <summary>A defense's durability and the game's broken and working checks for it, as read now.</summary>
internal readonly record struct DefenseState(int Current, int Max, bool IsBroken, bool IsOperational)
{
    public bool IsDamaged => Max > 0 && Current < Max;
}
