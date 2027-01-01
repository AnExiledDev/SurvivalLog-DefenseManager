using System.Linq;

namespace DefenseManager.Core;

/// <summary>
/// A press of a power button. The page sends the defense's instance id, for a type any defense of it. It is turned into
/// the defense's key (or its type) only now, from a fresh read, so the setting lands on the defense that stands there
/// at the moment of the press.
/// </summary>
public static class PowerPress
{
    public static string Set(SettingScope scope, long defenseId, PowerMode? mode, PowerScene? scene, PowerSlot slot, PowerMode global, UpgradeChain upgrades, bool isChinese = false)
    {
        if (scene == null) return Texts.NoGame.Pick(isChinese);

        var unit = scene.Defenses.FirstOrDefault(candidate => candidate.Id == defenseId);

        if (unit == null || !unit.IsElectrical) return Texts.NoSwitch.Pick(isChinese);

        return SettingPress.Set(scope, unit.Key, unit.ConfigId, unit.Name, mode, slot, global, upgrades, PowerModes.Label, isChinese);
    }
}
