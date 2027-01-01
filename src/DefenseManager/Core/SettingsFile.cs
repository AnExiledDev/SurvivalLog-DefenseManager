using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace DefenseManager.Core;

/// <summary>
/// A settings file: one tab-separated line per setting, for every save at once. A defense's line is
/// "save, defense, key, mode" and a type's is "save, type, furniture id, mode". The save is URI-escaped so a tab or a
/// line break in its name cannot split a line. Writing one save's settings replaces only the lines the mod reads for
/// it, so every other line stays exactly as it was: another save's, a comment, or one the mod cannot read, such as a
/// mode from a newer version or a hand edit.
/// </summary>
public sealed class SettingsFile<TMode>
    where TMode : struct
{
    private const char Separator = '\t';
    private const string DefenseKind = "defense";
    private const string TypeKind = "type";

    private readonly string _header;
    private readonly Func<string?, TMode?> _parse;
    private readonly Func<TMode, string> _name;

    /// <summary>The first line of the file, and the names its modes are written with and read back from.</summary>
    public SettingsFile(string header, Func<string?, TMode?> parse, Func<TMode, string> name)
    {
        _header = header;
        _parse = parse;
        _name = name;
    }

    public DefenseSettings<TMode> Read(string? text, string save)
    {
        var settings = DefenseSettings<TMode>.None;

        foreach (var fields in Lines(text).Select(Fields).Where(fields => IsSave(fields, save)))
        {
            if (_parse(fields[3]) is not { } mode) continue;

            if (IsDefense(fields, out var key)) settings = settings.WithDefense(key, mode);
            else if (IsType(fields, out var configId)) settings = settings.WithType(configId, mode);
        }

        return settings;
    }

    public string Write(string? text, string save, DefenseSettings<TMode> settings)
    {
        var file = new StringBuilder().Append(_header).Append('\n');
        var escaped = Uri.EscapeDataString(save);

        foreach (var line in Lines(text).Where(line => !IsReadSetting(Fields(line), save))) file.Append(line).Append('\n');

        foreach (var (key, mode) in settings.Defenses.OrderBy(entry => entry.Key.ToString(), StringComparer.Ordinal)) Append(file, escaped, DefenseKind, key.ToString(), mode);

        foreach (var (configId, mode) in settings.Types.OrderBy(entry => entry.Key)) Append(file, escaped, TypeKind, configId.ToString(CultureInfo.InvariantCulture), mode);

        return file.ToString();
    }

    private void Append(StringBuilder file, string save, string kind, string target, TMode mode) =>
        file.Append(string.Join(Separator, save, kind, target, _name(mode))).Append('\n');

    private IEnumerable<string> Lines(string? text) =>
        (text ?? "").Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0 && line != _header);

    private static string[] Fields(string line) => line.StartsWith('#') ? Array.Empty<string>() : line.Split(Separator);

    private static bool IsSave(string[] fields, string save) => fields.Length == 4 && Unescape(fields[0]) == save;

    /// <summary>A line of this save that <see cref="Read"/> takes in, so the settings being written stand in for it.</summary>
    private bool IsReadSetting(string[] fields, string save) =>
        IsSave(fields, save) && _parse(fields[3]) != null && (IsDefense(fields, out _) || IsType(fields, out _));

    private static bool IsDefense(string[] fields, out DefenseKey key)
    {
        key = default;

        return fields[1] == DefenseKind && DefenseKey.TryParse(fields[2], out key);
    }

    private static bool IsType(string[] fields, out int configId)
    {
        configId = 0;

        return fields[1] == TypeKind && TryConfigId(fields[2], out configId);
    }

    private static string? Unescape(string text)
    {
        try
        {
            return Uri.UnescapeDataString(text);
        }
        catch (UriFormatException)
        {
            return null;
        }
    }

    private static bool TryConfigId(string text, out int configId) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out configId);
}
