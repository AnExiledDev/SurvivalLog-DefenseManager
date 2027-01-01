using System;
using System.Collections.Generic;
using DefenseManager.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppIdList = Il2CppSystem.Collections.Generic.List<long>;
using Il2CppIds = Il2CppSystem.Collections.Generic.IReadOnlyList<long>;

namespace DefenseManager.Adapters;

/// <summary>
/// Puts the player's choice of who a defense attacks first into the game. The game hands its aiming and its strike the
/// list of living zombies to pick from, so a shorter list is all it takes: the one zombie to aim at, or the ones a
/// strike hits. Its own range, aim time, damage and ammo all stay. A zombie the player marked for a gun by hand still
/// goes first, since the game looks at that before the list. Static because a Harmony patch has nowhere else to look.
/// </summary>
internal static class TargetPatch
{
    private static readonly List<long> Hits = new();
    private static readonly Func<long, long> MarkedFor = ReadMark;

    private static TargetSession? _session;
    private static Il2CppIdList? _ids;
    private static Il2CppIds? _idsAsGiven;
    private static TowerCombatManager? _combat;
    private static bool _hasFailed;
    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks, TargetSession session)
    {
        _hooks = hooks;
        _session = session;
        hooks.Patch(
            typeof(TargetPatch),
            typeof(TowerCombatManager),
            nameof(TowerCombatManager.IsRangedAimReady),
            prefix: nameof(AimAtPick),
            done: "hooked who guns aim at",
            consequence: "guns pick their own targets");
        hooks.Patch(
            typeof(TargetPatch),
            typeof(TowerCombatManager),
            nameof(TowerCombatManager.FireDevice),
            prefix: nameof(StrikePicks),
            done: "hooked who defenses strike",
            consequence: "defenses that hit several zombies pick their own targets");
    }

    private static void AimAtPick(Furniture __0, TowerDeviceComponent __1, ref Il2CppIds __2, int __3)
    {
        if (_hasFailed || _session is not { } session || !TowerRow.IsAimMode(__3)) return;

        try
        {
            if (__0 == null || __1 == null || GameTowers.ModAttackOf(__0._AgentConfigId_k__BackingField) == ModAttack.PicksItsOwn) return;

            var picked = session.Aim(__0, __1);

            if (picked == TargetPicker.Nobody) return;

            Hits.Clear();
            Hits.Add(picked);
            __2 = ListOf(Hits);
        }
        catch (Exception ex)
        {
            Fail("picking who a gun aims at", ex);
        }
    }

    private static void StrikePicks(TowerCombatManager __instance, Furniture __0, TowerDeviceComponent __1, ref Il2CppIds __2)
    {
        if (_hasFailed || _session is not { } session) return;

        try
        {
            // Mod kit weapons hit in shapes around the zombie they aim at, and need the whole list for it.
            if (__0 == null || __1 == null || GameTowers.ModAttackOf(__0._AgentConfigId_k__BackingField) != ModAttack.None) return;

            _combat = __instance;

            if (session.TryPickHits(__0, __1, MarkedFor, Hits)) __2 = ListOf(Hits);
        }
        catch (Exception ex)
        {
            Fail("picking who a defense strikes", ex);
        }
    }

    private static long ReadMark(long defenseId)
    {
        var marks = _combat?.designatedTargets;

        return marks != null && marks.TryGetValue(defenseId, out var zombie) ? zombie : TargetPicker.Nobody;
    }

    /// <summary>One list, filled again each time: the game is done with it before the next defense's turn.</summary>
    private static Il2CppIds ListOf(List<long> ids)
    {
        _ids ??= new Il2CppIdList();
        _idsAsGiven ??= new Il2CppIds(_ids.Pointer);
        _ids.Clear();

        for (var i = 0; i < ids.Count; i++) _ids.Add(ids[i]);

        return _idsAsGiven;
    }

    /// <summary>Runs for every defense four times a second, so after one failure the game picks for good.</summary>
    private static void Fail(string what, Exception ex)
    {
        _hasFailed = true;
        _hooks?.Fail(what + ", the game picks from now on", ex);
    }
}
