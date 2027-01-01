using System;
using System.Collections.Generic;
using DefenseManager.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInterop.Runtime;
using Il2CppIds = Il2CppSystem.Collections.Generic.List<long>;

namespace DefenseManager.Adapters;

/// <summary>
/// The living zombies at the base, read from the id list the wave manager keeps of them, which
/// takes in stray zombies spawned between waves as well as a wave's. A pass in Proximity reads them twice a second
/// through a whole wave, so each zombie's game objects are kept by its id from one read to the next, and the id lists
/// are walked straight from memory when they are laid out as expected.
/// </summary>
internal sealed class ZombieParts
{
    private readonly Action<string> _log;
    private readonly AgentCache<ZombiePart> _cache = new();
    private readonly List<ZombiePart> _living = new();
    private readonly List<long> _ids = new();
    private readonly HashSet<long> _wanderers = new();
    private RawList? _raw;
    private bool _hasLearned;

    public ZombieParts(Action<string> log)
    {
        _log = log;
    }

    /// <summary>
    /// The zombies a defense can see: a zombie that is gone, dead or has no position is left out, never put at the
    /// map's origin where it would wake the defenses there. The few zombies that wander by the front door between
    /// waves are left out too: they never attack doors, windows or defenses, and the game takes them off that list
    /// when a wave starts and they join it. Defenses do shoot them, so <paramref name="isWithWanderers"/> takes them in.
    /// The list is filled again by the next read.
    /// </summary>
    public List<ZombiePart> Read(AgentManager agents, TowerWaveManager waves, GameLoad load, bool isWithWanderers = false)
    {
        _living.Clear();
        _cache.Begin(load, 0);
        CopyIds(waves.aliveZombieIds, _ids);
        CopyIds(isWithWanderers ? null : waves.doorWanderIds, _wanderers);

        foreach (var id in _ids)
        {
            if (!_wanderers.Contains(id)) Add(agents, id);
        }

        _cache.End();

        return _living;
    }

    /// <summary>Lets go of the zombies kept, so a pass that stops reading them does not hold their game objects.</summary>
    public void Forget() => _cache.Clear();

    /// <summary>
    /// The agent is looked up on every read, as the game does for its own id lists: a zombie the game has put away keeps
    /// its id and is not dead, but it is gone from the agent list. What is kept is the rest of its game objects.
    /// </summary>
    private void Add(AgentManager agents, long id)
    {
        var agent = agents.GetAgent(id);

        if (agent == null) return;

        var zombie = _cache.Find(id);

        if (zombie == null || !zombie.Is(agent)) zombie = _cache.Keep(id, new ZombiePart(agent, id));

        if (!zombie.IsDead && zombie.HasPosition) _living.Add(zombie);
    }

    private void CopyIds(Il2CppIds? ids, ICollection<long> into)
    {
        into.Clear();

        if (ids == null) return;

        if (TryOpen(ids, out var items, out var count))
        {
            for (var i = 0; i < count; i++) into.Add(RawList.Item(items, i).ToInt64());

            return;
        }

        for (var i = 0; i < ids.Count; i++) into.Add(ids[i]);
    }

    private bool TryOpen(Il2CppIds ids, out IntPtr items, out int count)
    {
        items = IntPtr.Zero;
        count = 0;
        Learn(ids);

        if (_raw == null) return false;

        if (_raw.TryOpen(ids.Pointer, out items, out count)) return true;

        _raw = null;
        _log("could not read the zombie id list directly, reading it through the game's objects instead (reported once)");

        return false;
    }

    private void Learn(Il2CppIds ids)
    {
        if (_hasLearned) return;

        _hasLearned = true;

        try
        {
            _raw = RawList.Learn(IL2CPP.il2cpp_object_get_class(ids.Pointer));
        }
        catch (Exception ex)
        {
            _log($"could not learn the zombie id list's layout, reading it through the game's objects instead: {ex.Message}");

            return;
        }

        if (_raw == null) _log("the zombie id list is not laid out as expected, reading it through the game's objects instead");
    }
}

/// <summary>
/// One zombie's game objects, kept while the game lists the same agent under the zombie's id and the agent still has
/// that id (the game hands a dead zombie's object to a new one under a new id).
/// </summary>
internal sealed class ZombiePart
{
    private readonly BaseAgent _agent;
    private readonly long _id;
    private readonly Zombie? _zombie;
    private TransformComponent? _transform;

    public ZombiePart(BaseAgent agent, long id)
    {
        _agent = agent;
        _id = id;
        _zombie = agent.TryCast<Zombie>();
    }

    public bool Is(BaseAgent agent) => agent.Pointer == _agent.Pointer && _agent._InstanceId_k__BackingField == _id;

    public bool IsDead => _agent._IsDead_k__BackingField;

    public long Id => _id;

    /// <summary>The game's defenses skip anything on the list that is no zombie. The numbers below are 0 then.</summary>
    public bool IsZombie => _zombie != null;

    public int TypeId => _zombie?._ZombieTypeId_k__BackingField ?? 0;

    public int Health => _zombie?._CurrentHP_k__BackingField ?? 0;

    public int MaxHealth => _zombie?._MaxHP_k__BackingField ?? 0;

    /// <summary>How fast it walks when nothing slows it.</summary>
    public float Speed => _zombie?._NominalMoveSpeed_k__BackingField ?? 0f;

    /// <summary>Asked again on each read until it has one.</summary>
    public bool HasPosition => FindTransform() != null;

    public Spot Position()
    {
        var transform = FindTransform();

        if (transform == null) return new Spot(0, 0, 0);

        var position = transform.Position;

        return new Spot(position.x, position.y, position.z);
    }

    private TransformComponent? FindTransform()
    {
        if (_transform != null && _transform._ownerInstanceId_k__BackingField == _id) return _transform;

        return _transform = AgentTools.GetAgentComponent<TransformComponent>(_agent);
    }
}
