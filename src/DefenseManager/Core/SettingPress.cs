using System;
using ExiledToolkit.Kit;

namespace DefenseManager.Core;

/// <summary>What a power or target button on the panel changes: the one defense, or every defense of its type.</summary>
public enum SettingScope
{
    Defense,
    Type,
}

/// <summary>
/// A press of a setting button: saves the value picked (null lets it go: a defense follows its type, a type the
/// global default) and says what it is now, or why it did not change.
/// </summary>
public static class SettingPress
{
    public static string Set<TMode>(SettingScope scope, DefenseKey key, int configId, string name, TMode? next, SettingsSlot<TMode> slot, TMode global, UpgradeChain upgrades, Func<TMode, bool, string> label, bool isChinese)
        where TMode : struct
    {
        var edit = scope switch
        {
            SettingScope.Defense => slot.SetDefense(key, next, upgrades),
            SettingScope.Type => slot.SetType(configId, next),
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, "unknown setting scope"),
        };
        var isType = scope == SettingScope.Type;
        var inherited = isType ? global : new SettingsPolicy<TMode>(slot.Settings, global).TypeMode(configId);

        var done = next is { } value
            ? (isType ? Texts.TypeSet : Texts.DefenseSet).Say(isChinese, name, label(value, isChinese))
            : (isType ? Texts.TypeFollowsGlobal : Texts.DefenseFollowsType).Say(isChinese, name, label(inherited, isChinese));

        return edit switch
        {
            SettingsEdit.Saved => done,
            SettingsEdit.NotSaved => JoinTexts.Sentences(isChinese, new[] { done, Texts.NotSaved.Pick(isChinese) }),
            SettingsEdit.NoSave => Texts.NoSave.Pick(isChinese),
            SettingsEdit.Unreadable => Texts.Unreadable.Pick(isChinese),
            _ => throw new InvalidOperationException("unknown settings edit " + edit),
        };
    }
}
