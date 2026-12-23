namespace ZBoard.Speech;

public enum EndpointState
{
    /// <summary>Weiter aufnehmen.</summary>
    Listening,

    /// <summary>Nach dem Sprechen ist es still geworden.</summary>
    Finished,

    /// <summary>Es wurde gar nicht gesprochen.</summary>
    NoSpeech,

    /// <summary>Längste Aufnahme erreicht.</summary>
    TooLong,
}

/// <summary>
/// Erkennt während der Aufnahme, wann der Nutzer fertig gesprochen hat: Lautstärke je 20 ms gegen einen
/// mitlaufenden Grundpegel. Nur für das Ende der Aufnahme – was Sprache ist, prüft das Plugin genauer.
/// </summary>
public sealed class SpeechEndpointer(int sampleRate, double maxSeconds)
{
    const double FrameSeconds = 0.02;
    const double SilenceAfterSpeech = 1.8;
    const double NoSpeechAfter = 6;
    const double MarginDb = 10;
    const double QuietestSpeechDb = -48;
    const double FloorRisePerSecond = 4;
    const int SpeechFrames = 4; // 80 ms am Stück, damit ein Knacken nicht zählt

    readonly int _frameLength = (int)(sampleRate * FrameSeconds);
    double _sum;
    int _filled;
    double _floor = -60;
    int _loudFrames;
    double _elapsed;
    double _lastSpeech = -1;

    /// <summary>Ob bisher gesprochen wurde.</summary>
    public bool HeardSpeech => _lastSpeech >= 0;

    public EndpointState Add(ReadOnlySpan<short> samples)
    {
        foreach (short sample in samples)
        {
            double value = sample / 32768.0;
            _sum += value * value;
            if (++_filled < _frameLength) continue;
            AddFrame(10 * Math.Log10(_sum / _frameLength + 1e-10));
            _sum = 0;
            _filled = 0;
        }

        if (HeardSpeech && _elapsed - _lastSpeech >= SilenceAfterSpeech) return EndpointState.Finished;
        if (!HeardSpeech && _elapsed >= NoSpeechAfter) return EndpointState.NoSpeech;
        return _elapsed >= maxSeconds ? EndpointState.TooLong : EndpointState.Listening;
    }

    void AddFrame(double level)
    {
        _elapsed += FrameSeconds;
        // Der Grundpegel folgt leisen Stellen sofort und steigt sonst nur langsam: Sprechpausen halten ihn unten,
        // ein gleichmäßig lauter Raum hebt ihn nach einigen Sekunden an.
        _floor = level < _floor ? level : Math.Min(level, _floor + FloorRisePerSecond * FrameSeconds);
        bool loud = level > Math.Max(_floor + MarginDb, QuietestSpeechDb);
        _loudFrames = loud ? _loudFrames + 1 : 0;
        if (_loudFrames >= SpeechFrames) _lastSpeech = _elapsed;
    }
}
