using ZBoard.Ime;
using Xunit;

namespace ZBoard.Core.Tests;

/// <summary>Weitertippen in einem angetippten Wort: Die Vorschläge gelten dem ganzen Wort (wie Gboard).</summary>
public class WordAroundCursorTests
{
    [Theory]
    [InlineData("Grü", "", "Grü", "")]                         // Cursor am Wortende (Antippen hinter "Grü")
    [InlineData("Liebe Grü", " von Patrick", "Grü", "")]       // Wortende mitten im Text
    [InlineData("Liebe Gr", "üsse von", "Gr", "üsse")]         // mitten im Wort: rechts bis zum Leerzeichen
    [InlineData("Liebe ", "Grüsse", "", "Grüsse")]             // Cursor am Wortanfang
    [InlineData("Liebe Grü", "sse.", "Grü", "sse")]            // Satzzeichen beendet das Wort
    [InlineData("Weg ist E-Ma", "il", "E-Ma", "il")]           // Bindestrich im Wort
    [InlineData("Haste 'Grü", "'", "Grü", "")]                 // Anführungsstriche gehören nicht zum Wort
    [InlineData("Größ", "e", "Größ", "e")]
    public void Finds_whole_word(string before, string after, string left, string right) =>
        Assert.Equal((left, right), TextBoundaries.WordAroundCursor(before, after, beforeFull: false, afterFull: false));

    [Theory]
    [InlineData("Liebe ", "")]                                 // kein Wort am Cursor
    [InlineData("Liebe ", " Grüsse")]
    [InlineData("", "")]
    [InlineData("Bis 42", "")]                                 // nur Ziffern
    [InlineData("mail@exa", "mple.de")]                        // Teil einer Adresse
    [InlineData("www.exa", "mple")]                            // Link
    [InlineData("#zbo", "ard")]                                // Hashtag
    [InlineData("Sieh nach: beso", "ci.de")]                   // Domain
    [InlineData("pat", "@zeriadtke.de")]
    public void Leaves_other_text_alone(string before, string after) =>
        Assert.Null(TextBoundaries.WordAroundCursor(before, after, beforeFull: false, afterFull: false));

    [Fact]
    public void Word_reaching_window_start_is_ignored() =>
        Assert.Null(TextBoundaries.WordAroundCursor("abschnittsweise", "", beforeFull: true, afterFull: false));

    [Fact]
    public void Word_reaching_window_end_is_ignored() =>
        Assert.Null(TextBoundaries.WordAroundCursor("ab", "schnittsweise", beforeFull: false, afterFull: true));

    [Fact]
    public void Overlong_word_is_ignored() =>
        Assert.Null(TextBoundaries.WordAroundCursor(new string('a', 30), new string('a', 11), beforeFull: false, afterFull: false));
}
