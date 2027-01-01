using System.Linq;

namespace DefenseManager.Core;

/// <summary>A press of a target button: who the defense, or every defense of its type, attacks first.</summary>
public static class TargetPress
{
    /// <param name="survey">A fresh read, so the setting lands on the defense that stands there now. Null with no game loaded.</param>
    public static string Set(SettingScope scope, long defenseId, TargetPriority? priority, Survey? survey, TargetSlot slot, TargetPriority global, UpgradeChain upgrades, bool isChinese = false)
    {
        if (survey == null) return Texts.NoGame.Pick(isChinese);

        var defense = survey.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (defense == null || survey.KindOf(defense) is not { PicksTargets: true }) return Texts.NoTargets.Pick(isChinese);

        return SettingPress.Set(scope, DefenseKey.Of(defense.ConfigId, defense.Position), defense.ConfigId, defense.Name, priority, slot, global, upgrades, TargetPriorities.Label, isChinese);
    }
}
