using System;
using System.Globalization;

namespace DefenseManager.Core;

/// <summary>
/// What the panel and HUD button scripts ask for. They send "slmod|defensemanager|" followed by a verb and its
/// arguments (a defense id, a row, a yard square and a packed defense, a power mode or a target, a setting and its value); anything else parses to Unknown so it can
/// be logged rather than acted on (the script's "diag|..." notes land there on purpose).
/// </summary>
public abstract record PageCommand
{
    public const string Prefix = "slmod|defensemanager|";

    /// <summary>What the page sends for "no setting of its own" in place of a power mode's or a target's name.</summary>
    public const string NoMode = "none";

    private PageCommand()
    {
    }

    /// <summary>The HUD button was clicked: open the panel, or close it when it is open.</summary>
    public sealed record Toggle : PageCommand;

    public sealed record Close : PageCommand;

    public sealed record RepairAll : PageCommand;

    public sealed record ClearBroken : PageCommand;

    /// <summary>Repair every damaged defense in one row of the yard grid, counted from 1 at the house.</summary>
    public sealed record RepairRow(int Row) : PageCommand;

    public sealed record Repair(long DefenseId) : PageCommand;

    public sealed record Remove(long DefenseId) : PageCommand;

    public sealed record Reload(long DefenseId) : PageCommand;

    public sealed record ReloadAll : PageCommand;

    public sealed record Upgrade(long DefenseId) : PageCommand;

    /// <summary>Install a packed defense, by its furniture id, on a yard square, by the game's name for the square.</summary>
    public sealed record Install(string Square, int ConfigId) : PageCommand;

    /// <summary>Buy a yard square, by the game's name for it, with Survival Points.</summary>
    public sealed record Buy(string Square) : PageCommand;

    /// <summary>Move a standing defense to a yard square.</summary>
    public sealed record Move(long DefenseId, string Square) : PageCommand;

    /// <summary>Take a planned install (keyed by its package) or move (keyed by its defense) out of the game's plan queue.</summary>
    public sealed record Cancel(PlanKind Kind, long Id) : PageCommand;

    /// <summary>A power mode picked for that one defense; null lets it follow its type.</summary>
    public sealed record Power(long DefenseId, PowerMode? Mode) : PageCommand;

    /// <summary>A power mode picked for every defense of that defense's type; null lets the type follow the global default.</summary>
    public sealed record PowerType(long DefenseId, PowerMode? Mode) : PageCommand;

    /// <summary>Who that one defense attacks first; null lets it follow its type.</summary>
    public sealed record Target(long DefenseId, TargetPriority? Priority) : PageCommand;

    /// <summary>Who every defense of that defense's type attacks first; null lets the type follow the global default.</summary>
    public sealed record TargetType(long DefenseId, TargetPriority? Priority) : PageCommand;

    /// <summary>A change on the panel's Settings tab.</summary>
    public sealed record Setting(SettingChange Change) : PageCommand;

    /// <summary>A text box in the window took the keyboard (true) or let it go (false).</summary>
    public sealed record Focus(bool IsTyping) : PageCommand;

    /// <summary>The page script just installed itself.</summary>
    public sealed record Ready : PageCommand;

    /// <summary>The page has no script, usually because the web view reloaded.</summary>
    public sealed record NoScript : PageCommand;

    /// <summary>The page was sent a row by its id alone and has no such row, so it asks for the whole view again.</summary>
    public sealed record Resend : PageCommand;

    public sealed record Unknown(string Text) : PageCommand;

    public static bool IsOurs(string? message) => message is not null && message.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>Parses a whole message, prefix included.</summary>
    public static PageCommand Parse(string message)
    {
        if (!IsOurs(message)) return new Unknown(message);

        var parts = message.Substring(Prefix.Length).Split('|');

        return (parts[0], parts.Length) switch
        {
            ("toggle", 1) => new Toggle(),
            ("close", 1) => new Close(),
            ("focus", 2) when parts[1] is "0" or "1" => new Focus(parts[1] == "1"),
            ("repairall", 1) => new RepairAll(),
            ("clearbroken", 1) => new ClearBroken(),
            ("repairrow", 2) when TryRow(parts[1], out var row) => new RepairRow(row),
            ("repair", 2) when TryId(parts[1], out var id) => new Repair(id),
            ("remove", 2) when TryId(parts[1], out var id) => new Remove(id),
            ("reload", 2) when TryId(parts[1], out var id) => new Reload(id),
            ("reloadall", 1) => new ReloadAll(),
            ("upgrade", 2) when TryId(parts[1], out var id) => new Upgrade(id),
            ("install", 3) when parts[1].Length > 0 && TryConfigId(parts[2], out var configId) => new Install(parts[1], configId),
            ("buy", 2) when parts[1].Length > 0 => new Buy(parts[1]),
            ("move", 3) when TryId(parts[1], out var id) && parts[2].Length > 0 => new Move(id, parts[2]),
            ("cancel", 3) when TryKind(parts[1], out var kind) && TryId(parts[2], out var id) => new Cancel(kind, id),
            ("power", 3) when TryId(parts[1], out var id) && TryMode(parts[2], out var mode) => new Power(id, mode),
            ("powertype", 3) when TryId(parts[1], out var id) && TryMode(parts[2], out var mode) => new PowerType(id, mode),
            ("target", 3) when TryId(parts[1], out var id) && TryPriority(parts[2], out var priority) => new Target(id, priority),
            ("targettype", 3) when TryId(parts[1], out var id) && TryPriority(parts[2], out var priority) => new TargetType(id, priority),
            ("set", 3) when SettingChange.Parse(parts[1], parts[2]) is { } change => new Setting(change),
            ("ready", 1) => new Ready(),
            ("noscript", 1) => new NoScript(),
            ("resend", 1) => new Resend(),
            _ => new Unknown(message),
        };
    }

    private static bool TryId(string text, out long id) => long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out id);

    private static bool TryConfigId(string text, out int configId) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out configId) && configId > 0;

    private static bool TryRow(string text, out int row) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out row) && row > 0;

    private static bool TryKind(string text, out PlanKind kind)
    {
        kind = text == "move" ? PlanKind.Move : PlanKind.Install;

        return text is "install" or "move";
    }

    private static bool TryPriority(string text, out TargetPriority? priority)
    {
        priority = text == NoMode ? null : TargetPriorities.Parse(text);

        return text == NoMode || priority != null;
    }

    private static bool TryMode(string text, out PowerMode? mode)
    {
        mode = text == NoMode ? null : PowerModes.Parse(text);

        return text == NoMode || mode != null;
    }
}
