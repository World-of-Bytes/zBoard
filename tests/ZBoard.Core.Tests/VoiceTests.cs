using ZBoard.Speech;
using ZBoard.Voice;
using Xunit;

namespace ZBoard.Core.Tests;

public class VoiceRoutingTests
{
    static VoiceRoute Choose(bool onDevice = true, OfflineSupport support = OfflineSupport.Installed, bool failed = false,
        bool offlineOnly = true, bool online = true, bool plugin = true) =>
        VoiceRouting.Choose(onDevice, support, failed, offlineOnly, online, plugin);

    [Theory]
    [InlineData(OfflineSupport.Installed)]
    [InlineData(OfflineSupport.Unknown)] // Android 12: nicht abfragbar, also ausprobieren
    public void SystemComesFirst(OfflineSupport support) => Assert.Equal(VoiceRoute.SystemOffline, Choose(support: support));

    [Fact]
    public void PluginStepsInWhenTheSystemCannot()
    {
        Assert.Equal(VoiceRoute.Plugin, Choose(onDevice: false, support: OfflineSupport.Unknown));
        Assert.Equal(VoiceRoute.Plugin, Choose(support: OfflineSupport.Unsupported));
        Assert.Equal(VoiceRoute.Plugin, Choose(support: OfflineSupport.Downloadable));
        Assert.Equal(VoiceRoute.Plugin, Choose(support: OfflineSupport.Unknown, failed: true));
        // auch bei erlaubter Online-Erkennung: das Plugin bleibt auf dem Gerät
        Assert.Equal(VoiceRoute.Plugin, Choose(onDevice: false, offlineOnly: false));
    }

    [Fact]
    public void WithoutPluginOnlineNeedsPermission()
    {
        Assert.Equal(VoiceRoute.None, Choose(onDevice: false, plugin: false));
        Assert.Equal(VoiceRoute.SystemOnline, Choose(onDevice: false, plugin: false, offlineOnly: false));
        Assert.Equal(VoiceRoute.None, Choose(onDevice: false, plugin: false, offlineOnly: false, online: false));
        Assert.Equal(VoiceRoute.None, Choose(support: OfflineSupport.Unsupported, plugin: false));
        Assert.Equal(VoiceRoute.SystemOffline, Choose(support: OfflineSupport.Downloadable, plugin: false));
    }

    [Fact]
    public void ReadsLanguageLists()
    {
        Assert.Equal(OfflineSupport.Installed, VoiceRouting.SupportFor("de-DE", ["en-US", "de-AT"], [], []));
        Assert.Equal(OfflineSupport.Downloadable, VoiceRouting.SupportFor("de-DE", ["en-US"], ["de-DE"], []));
        Assert.Equal(OfflineSupport.Downloadable, VoiceRouting.SupportFor("de-DE", ["en-US"], [], ["de-DE"]));
        Assert.Equal(OfflineSupport.Unsupported, VoiceRouting.SupportFor("hu-HU", ["en-US"], null, ["de-DE"]));
        Assert.Equal(OfflineSupport.Unknown, VoiceRouting.SupportFor("de-DE", [], null, []));
        Assert.Equal(OfflineSupport.Installed, VoiceRouting.SupportFor("zh-CN", ["cmn-Hans-CN"], [], []));
    }
}

public class SpeechEndpointerTests
{
    const int Rate = 16_000;

    /// <summary>Spielt Abschnitte (Sekunden, Lautstärke 0–1) ab; liefert Ergebnis und Zeitpunkt.</summary>
    static (EndpointState State, double Seconds) Play(double maxSeconds, params (double Seconds, double Amplitude)[] parts)
    {
        var endpointer = new SpeechEndpointer(Rate, maxSeconds);
        int position = 0;
        foreach (var (seconds, amplitude) in parts)
        {
            for (int block = 0; block < (int)(seconds * 10); block++)
            {
                var samples = new short[Rate / 10];
                for (int i = 0; i < samples.Length; i++, position++)
                {
                    samples[i] = (short)(amplitude * 32767 * Math.Sin(2 * Math.PI * 200 * position / Rate));
                }

                var state = endpointer.Add(samples);
                if (state != EndpointState.Listening) return (state, position / (double)Rate);
            }
        }

        return (EndpointState.Listening, position / (double)Rate);
    }

    [Fact]
    public void EndsAfterSpeechAndSilence()
    {
        var (state, seconds) = Play(60, (0.5, 0.001), (2, 0.2), (1, 0.001), (1, 0.2), (5, 0.001));
        Assert.Equal(EndpointState.Finished, state); // die Pause von 1 s beendet nicht
        Assert.InRange(seconds, 6.2, 6.5);
    }

    [Fact]
    public void SpeechRightFromTheStartCounts() =>
        Assert.Equal(EndpointState.Finished, Play(60, (1, 0.2), (3, 0.001)).State);

    [Fact]
    public void SilenceEndsWithoutSpeech() => Assert.Equal(EndpointState.NoSpeech, Play(60, (10, 0.001)).State);

    [Fact]
    public void SteadyNoiseDoesNotRecordForever() =>
        Assert.InRange(Play(60, (30, 0.02)).Seconds, 1, 15);

    [Fact]
    public void StopsAtTheLimit()
    {
        var talking = Enumerable.Range(0, 20).SelectMany(_ => new[] { (0.8, 0.2), (0.2, 0.001) }).ToArray();
        var (state, seconds) = Play(10, talking);
        Assert.Equal(EndpointState.TooLong, state);
        Assert.InRange(seconds, 9.9, 10.1);
    }
}

public class SpeechCompactionTests
{
    const int Rate = 16_000;

    static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void CutsLongSilence()
    {
        var samples = Enumerable.Range(0, 20 * Rate).Select(i => i / (20f * Rate)).ToArray();
        var cut = SpeechCompaction.Cut(samples, Rate, [(S(2), S(4)), (S(12), S(15))]);
        Assert.Equal(97_600, cut.Length); // 2,4 s + 3,4 s (je 0,2 s Rand) + 0,3 s Lücke
        Assert.Equal(samples[(int)(1.8 * Rate)], cut[0]);
        Assert.Equal(samples[(int)(11.8 * Rate)], cut[(int)(2.7 * Rate)]);
    }

    [Fact]
    public void MergesCloseSegmentsAndStaysInside() =>
        Assert.Equal(51_200, SpeechCompaction.Cut(new float[5 * Rate], Rate, [(S(0.1), S(1)), (S(1.5), S(2)), (S(4.5), S(6))]).Length);

    [Fact]
    public void NoSpeechIsEmpty() => Assert.Empty(SpeechCompaction.Cut(new float[3 * Rate], Rate, []));
}

public class TranscriptCleanupTests
{
    [Theory]
    [InlineData(" Untertitel im Auftrag des ZDF, 2017")]
    [InlineData(" Untertitel der Amara.org-Community")]
    [InlineData(" Vielen Dank fürs Zuschauen!")]
    [InlineData(" Thanks for watching!")]
    [InlineData(" Субтитры сделал DimaTorzok")]
    [InlineData(" [Musik]")]
    [InlineData(" (applause)")]
    [InlineData("  ")]
    public void RemovesInventedText(string text) => Assert.True(TranscriptCleanup.IsInvented(text));

    [Theory]
    [InlineData(" Ich habe gestern einen Film mit Untertiteln geschaut.")]
    [InlineData(" Vielen Dank für das Zuhören.")]
    [InlineData(" Danke, bis morgen (vielleicht).")]
    public void KeepsDictatedText(string text) => Assert.False(TranscriptCleanup.IsInvented(text));

    [Fact]
    public void JoinsSegments()
    {
        Assert.Equal("Heute war ich draußen. Es war schön.", TranscriptCleanup.Join([" Heute war ich draußen.", " [Musik]", " Es war schön."]));
        Assert.Equal("今天天气很好。我们走吧。", TranscriptCleanup.Join(["今天天气很好。", "我们走吧。"]));
    }
}

public class VoiceModelTests
{
    [Fact]
    public void WhisperCoversEveryKeyboardLanguage() =>
        Assert.All(ZBoard.Keyboard.Layouts.LanguageNames.Keys, code => Assert.True(VoiceModels.Supports(code), code));

    [Fact]
    public void RecognizesModelFiles()
    {
        Assert.True(VoiceModels.HasModelHeader([0x6C, 0x6D, 0x67, 0x67, 1]));
        Assert.False(VoiceModels.HasModelHeader("<html>"u8));
    }
}
