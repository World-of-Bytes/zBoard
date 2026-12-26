using ZBoard.Reader;
using Xunit;

namespace ZBoard.Core.Tests;

public class ReplyTrackerTests
{
    /// <summary>Bildschirm mit Texten untereinander, je 100 Pixel hoch.</summary>
    static ScreenSnapshot Screen(string? input, params string[] texts) =>
        new([.. texts.Select((t, i) => new ScreenText(t, i * 100, i * 100 + 90))], input);

    readonly ReplyTracker _tracker = new("kommst du heute", 0);
    readonly List<string> _spoken = [];
    long _now;

    /// <summary>Bildschirm eine Zeit lang zeigen, abgefragt alle 500 ms wie im Dienst.</summary>
    void Show(ScreenSnapshot? screen, long ms = 500)
    {
        for (long end = _now + ms; _now < end;)
        {
            _now += 500;
            if (_tracker.Update(screen, _now) is { } text) _spoken.Add(text);
        }
    }

    [Fact]
    public void ReadsTheNextAnswer()
    {
        Show(Screen("Kommst du heute", "Hallo"));
        Show(Screen("", "Hallo", "Kommst du heute", "12:31", "Gesendet"), 5000);
        Assert.Equal(ReplyPhase.Sent, _tracker.Phase);
        Show(Screen("", "Hallo", "Kommst du heute", "12:31", "Ja, um acht.", "12:32"), 3000);
        Assert.Equal(["Ja, um acht."], _spoken);
    }

    [Fact]
    public void StaysSilentWithoutSending()
    {
        Show(Screen("Kommst du heute", "Hallo"));
        Show(Screen("", "Hallo", "Bist du noch da?"), 10_000); // Diktat gelöscht statt gesendet
        Assert.Empty(_spoken);
        Assert.Equal(ReplyPhase.Dictated, _tracker.Phase);
    }

    [Fact]
    public void WaitsForAStreamedAnswer()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "kommst du heute", "Denkt nach …"), 6000);
        Show(Screen("", "kommst du heute", "Gern,"));
        Show(Screen("", "kommst du heute", "Gern, ich komme"), 1000);
        Assert.Empty(_spoken);
        Show(Screen("", "kommst du heute", "Gern, ich komme um acht."), 12_000);
        Assert.Equal(["Gern, ich komme um acht."], _spoken);
    }

    [Fact]
    public void ReadsOnlyTheRestAfterAPause()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "kommst du heute", "Erster Satz."), 3000);
        Show(Screen("", "kommst du heute", "Erster Satz. Zweiter Satz.", "Neuer Absatz."), 3000);
        Assert.Equal(["Erster Satz.", "Zweiter Satz.\nNeuer Absatz."], _spoken);
    }

    [Fact]
    public void FollowsAnAnswerThatPushesTheOwnMessageOut()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "kommst du heute", "Absatz eins."));
        Show(Screen("", "Absatz eins.", "Absatz zwei."));
        Show(Screen("", "Absatz zwei.", "Absatz drei."), 3000);
        Assert.Equal(["Absatz eins.\nAbsatz zwei.\nAbsatz drei."], _spoken);
    }

    [Fact]
    public void IgnoresOlderMessagesAndOtherChats()
    {
        Show(Screen("kommst du heute", "Hallo"));
        Show(Screen("", "Hallo", "kommst du heute"));
        Show(Screen("", "Ganz alte Nachricht", "Noch eine", "Hallo"), 5000); // hochgescrollt
        Show(Screen("", "Chat mit jemand anderem"), 5000);
        Assert.Empty(_spoken);
    }

    [Fact]
    public void ReadsAnAnswerThatWasSeenBefore()
    {
        Show(Screen("kommst du heute", "Ok"));
        Show(Screen("", "Ok", "kommst du heute", "Ok"), 3000);
        Assert.Equal(["Ok"], _spoken);
    }

    [Fact]
    public void KeepsUpWithEditsAndPlaceholders()
    {
        Show(Screen("kommst du heute", "Hallo"));
        Show(Screen("kommst du morgen um acht", "Hallo"));
        Show(Screen("Nachricht schreiben", "Hallo")); // Platzhalter statt leerem Feld
        Show(Screen("Nachricht schreiben", "Hallo", "Kommst du morgen um acht", "Klar"), 3000);
        Assert.Equal(["Klar"], _spoken);
    }

    [Fact]
    public void SkipsFurtherOwnMessages()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "kommst du heute"));
        Show(Screen("Oder morgen?", "kommst du heute"));
        Show(Screen("", "kommst du heute", "Oder morgen?"), 5000);
        Show(Screen("", "kommst du heute", "Oder morgen?", "Morgen"), 3000);
        Assert.Equal(["Morgen"], _spoken);
    }

    [Fact]
    public void FindsTheOwnMessageInsideADescription()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "Du: Kommst du heute, 12:31, gelesen", "Anna: Ja"), 3000);
        Assert.Equal(["Anna: Ja"], _spoken);
    }

    [Fact]
    public void PausesWhileAnotherAppIsOpen()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "kommst du heute"));
        Show(null, 60_000);
        Show(Screen("", "kommst du heute", "Ja"), 3000);
        Assert.Equal(["Ja"], _spoken);
    }

    [Fact]
    public void EndsAfterTheAnswerAndAfterTheWait()
    {
        Show(Screen("kommst du heute"));
        Show(Screen("", "kommst du heute", "Ja"), 14_000);
        Assert.Equal(ReplyPhase.Done, _tracker.Phase);

        var idle = new ReplyTracker("hallo", 0);
        idle.Update(Screen("hallo"), 500);
        idle.Update(null, ReplyTracker.WaitMs + 1);
        Assert.Equal(ReplyPhase.Done, idle.Phase);
    }

    [Theory]
    [InlineData("12:31", true)]
    [InlineData("9:05 PM", true)]
    [InlineData("Zugestellt", true)]
    [InlineData("Anna schreibt …", true)]
    [InlineData("Um 12:31", false)]
    [InlineData("👍", false)]
    [InlineData("Ich weiß noch nicht, mal sehen, ob es passt…", false)]
    public void KnowsWhatIsNotAnAnswer(string text, bool noise) => Assert.Equal(noise, ReplyTracker.IsNoise(text));
}

public class SpeechTextTests
{
    [Fact]
    public void SplitsLongTextAtSentences()
    {
        Assert.Equal(["Kurz."], SpeechText.Split(" Kurz. ", 100));
        Assert.Equal(["Eins ist da.", "Zwei auch."], SpeechText.Split("Eins ist da. Zwei auch.", 15));
        Assert.All(SpeechText.Split(new string('a', 95), 10), part => Assert.InRange(part.Length, 1, 10));
        Assert.Empty(SpeechText.Split("  ", 10));
    }
}
