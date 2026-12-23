using System.Text;
using System.Text.RegularExpressions;

namespace ZBoard.Voice;

/// <summary>
/// Entfernt, was Whisper in Stille oder Rauschen erfindet: Untertitel-Abspänne und Geräuschangaben wie „[Musik]“.
/// Diktiertes soll nicht wegfallen, deshalb nur eng gefasste Muster für ganze Abschnitte.
/// </summary>
public static partial class TranscriptCleanup
{
    [GeneratedRegex(@"^\W*(untertitel(ung)?( im auftrag| von| der| des| durch|:)|subtitles by|sous-titr\w+ (réalisé|par|fait)|subt[ií]tulos (realizados|por)|sottotitoli (creati|a cura)|субтитры (сделал|создавал|делал)|©)|amara\.org", RegexOptions.IgnoreCase)]
    private static partial Regex SubtitleCredit();

    [GeneratedRegex(@"^\W*((vielen )?dank (fürs|für's|für das) zuschauen|thank(s| you)( so much)? for watching|merci d'avoir regardé)", RegexOptions.IgnoreCase)]
    private static partial Regex ThanksForWatching();

    [GeneratedRegex(@"^\s*(\[[^\]]*\]|\([^)]*\)|\*[^*]*\*|♪.*)[\s.]*$")]
    private static partial Regex SoundDescription();

    public static bool IsInvented(string segment) =>
        string.IsNullOrWhiteSpace(segment) || SubtitleCredit().IsMatch(segment) || ThanksForWatching().IsMatch(segment)
        || SoundDescription().IsMatch(segment);

    /// <summary>
    /// Fügt die Abschnitte zu einem Text zusammen. Leerzeichen setzt Whisper selbst an den Anfang eines Abschnitts,
    /// wo die Sprache sie braucht (im Chinesischen nicht).
    /// </summary>
    public static string Join(IEnumerable<string> segments)
    {
        var text = new StringBuilder();
        foreach (string segment in segments)
        {
            if (!IsInvented(segment)) text.Append(segment);
        }

        return text.ToString().Trim();
    }
}
