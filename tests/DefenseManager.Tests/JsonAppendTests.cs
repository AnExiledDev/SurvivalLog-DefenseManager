using System.Globalization;
using System.Text;
using DefenseManager.Core;
using ExiledToolkit.Web;
using Xunit;

namespace DefenseManager.Tests;

public class JsonAppendTests
{
    private static string Text(string? text) => new StringBuilder().AppendText(text).ToString();

    /// <summary>Text with nothing to escape skips JsText, so every character has to come out the way JsText writes it.</summary>
    [Fact]
    public void Every_character_is_written_the_way_JsText_writes_it()
    {
        for (var code = 0; code <= char.MaxValue; code++)
        {
            var text = ((char)code).ToString();

            Assert.Equal(JsText.Literal(text), Text(text));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("Spike trap")]
    [InlineData("\u5730\u523a\u9677\u9631")]
    [InlineData("a \"quoted\" name")]
    [InlineData("C:\\saves\\one")]
    [InlineData("</script><b>bold</b>")]
    [InlineData("tab\there")]
    [InlineData("line\u2028break")]
    public void Names_come_out_the_way_JsText_writes_them(string name)
    {
        Assert.Equal(JsText.Literal(name), Text(name));
    }

    [Fact]
    public void No_text_is_null()
    {
        Assert.Equal("null", Text(null));
    }

    /// <summary>A player's language must not change the numbers the page reads.</summary>
    [Fact]
    public void Numbers_are_written_the_same_in_every_language()
    {
        var before = CultureInfo.CurrentCulture;

        try
        {
            var odd = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            odd.NumberFormat.NegativeSign = "~";
            odd.NumberFormat.NumberGroupSeparator = " ";
            CultureInfo.CurrentCulture = odd;

            var json = new StringBuilder().AppendNumber(-1234567).Append(',').AppendNumberOrNull(-5).Append(',').AppendNumberOrNull(null).ToString();

            Assert.Equal("-1234567,-5,null", json);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
