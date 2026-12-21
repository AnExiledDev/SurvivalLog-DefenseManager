using System.Globalization;
using System.Text;
using ExiledToolkit.Web;

namespace DefenseManager.Core;

/// <summary>
/// Writes JSON values straight into a builder, so a view with hundreds of rows is one string rather than one per value
/// joined up afterwards.
/// </summary>
public static class JsonAppend
{
    /// <summary>
    /// A string, written the way <see cref="JsText.Literal"/> writes it, or null. Most text has nothing to escape and
    /// goes in as it is. The rest goes through JsText, so what gets escaped is decided in one place.
    /// </summary>
    public static StringBuilder AppendText(this StringBuilder json, string? text)
    {
        if (text is null) return json.Append("null");
        if (!IsPlain(text)) return json.Append(JsText.Literal(text));

        return json.Append('"').Append(text).Append('"');
    }

    public static StringBuilder AppendNumber(this StringBuilder json, long value) => json.Append(CultureInfo.InvariantCulture, $"{value}");

    public static StringBuilder AppendNumberOrNull(this StringBuilder json, int? value) => value is { } number ? json.AppendNumber(number) : json.Append("null");

    public static StringBuilder AppendFlag(this StringBuilder json, bool value) => json.Append(value ? "true" : "false");

    /// <summary>False when the text holds a character JsText escapes: a quote, a backslash, a control character, '&lt;' or a line or paragraph separator.</summary>
    private static bool IsPlain(string text)
    {
        foreach (var character in text)
        {
            if (character is '"' or '\\' or '<' or < ' ' or '\u2028' or '\u2029') return false;
        }

        return true;
    }
}
