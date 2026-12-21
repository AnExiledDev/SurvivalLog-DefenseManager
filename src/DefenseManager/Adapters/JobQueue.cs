using System;
using System.Runtime.InteropServices;
using DefenseManager.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInterop.Runtime;
using Il2CppActions = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.Battle.Logic.AgentAction>;

namespace DefenseManager.Adapters;

/// <summary>
/// The character's jobs, each as its action and target, read once per panel read. The game's checks for a job aimed at
/// a defense (ActionManager.HasActionWithTarget and HasActionInQueue) each walk the same three places: the job under
/// way, the queue, and the jobs lined up but not started yet. Asked for every defense, that walk ran hundreds of times
/// a read in a big yard. Like those checks, a character the game keeps no job record for has no jobs at all, lined up
/// or not. The lists are read straight from memory when they are laid out as expected.
/// </summary>
internal sealed class JobQueue
{
    private readonly Action<string> _log;
    private readonly JobSet _jobs = new();
    private RawList? _raw;
    private int _actionAt;
    private int _targetAt;
    private bool _hasLearned;

    public JobQueue(Action<string> log)
    {
        _log = log;
    }

    public void Read(ActionManager actions, LeadingRole role)
    {
        _jobs.Clear();

        var source = actions.GetActionSource(role.InstanceId);

        if (source == null) return;

        Add(source._CurrentAction_k__BackingField);

        var queue = source._ActionList_k__BackingField;

        // The game's checks stop at a missing queue and never get to the jobs lined up, so this stops there too.
        if (queue == null) return;

        AddAll(queue);
        AddAll(AgentTools.GetAgentComponent<ActionCacheComponent>(role)?._ActionCache_k__BackingField);
    }

    public bool HasTarget(long target) => _jobs.HasTarget(target);

    public bool Has(int action, long target) => _jobs.Has(action, target);

    private void AddAll(Il2CppActions? list)
    {
        if (list == null) return;

        if (TryOpen(list, out var items, out var count))
        {
            for (var i = 0; i < count; i++) AddRaw(RawList.Item(items, i));

            return;
        }

        for (var i = 0; i < list.Count; i++) Add(list[i]);
    }

    private void Add(AgentAction? action)
    {
        if (action != null) _jobs.Add(action._ActionId_k__BackingField, action._TargetId_k__BackingField);
    }

    private void AddRaw(IntPtr action)
    {
        if (action != IntPtr.Zero) _jobs.Add(Marshal.ReadInt32(action, _actionAt), Marshal.ReadInt64(action, _targetAt));
    }

    private bool TryOpen(Il2CppActions list, out IntPtr items, out int count)
    {
        items = IntPtr.Zero;
        count = 0;
        Learn(list);

        if (_raw == null) return false;

        if (_raw.TryOpen(list.Pointer, out items, out count)) return true;

        _raw = null;
        _log("could not read the character's jobs directly, reading them through the game's objects instead (reported once)");

        return false;
    }

    /// <summary>The list layout and the job's two fields come from the game's type data, once.</summary>
    private void Learn(Il2CppActions list)
    {
        if (_hasLearned) return;

        _hasLearned = true;

        try
        {
            var job = Il2CppClassPointerStore<AgentAction>.NativeClassPtr;

            _actionAt = RawDictionary.FieldOffset(job, "_ActionId_k__BackingField");
            _targetAt = RawDictionary.FieldOffset(job, "_TargetId_k__BackingField");
            _raw = _actionAt > 0 && _targetAt > 0 ? RawList.Learn(IL2CPP.il2cpp_object_get_class(list.Pointer)) : null;
        }
        catch (Exception ex)
        {
            _log($"could not learn the job list's layout, reading it through the game's objects instead: {ex.Message}");

            return;
        }

        if (_raw == null) _log("the job list is not laid out as expected, reading it through the game's objects instead");
    }
}
