using System.Buffers.Binary;
using Whisper.net;

namespace ZBoard.Voice;

/// <summary>
/// Spracherkennung auf dem Gerät mit whisper.cpp (Whisper.net). Vor dem Erkennen schneidet Silero-VAD die Stille
/// heraus. Das Modell bleibt zwischen zwei Diktaten geladen und wird nach <see cref="IdleTime"/> freigegeben.
/// Ohne Android-Abhängigkeiten, damit es sich testen lässt.
/// </summary>
public sealed class WhisperEngine : IDisposable
{
    public const int SampleRate = 16_000;
    static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(3);

    readonly string _vadPath;
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly Timer _idle;
    WhisperFactory? _factory;
    string? _factoryPath;

    public WhisperEngine(string vadPath)
    {
        _vadPath = vadPath;
        _idle = new Timer(_ => ReleaseIfUnused());
    }

    /// <summary>Lädt das Modell schon einmal, während noch gesprochen wird.</summary>
    public async Task WarmUpAsync(string modelPath)
    {
        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Load(modelPath));
        }
        finally
        {
            KeepForAWhile();
            _gate.Release();
        }
    }

    /// <summary>Erkennt eine Aufnahme (PCM16, 16 kHz, mono). Leer, wenn nicht gesprochen wurde.</summary>
    public async Task<string> TranscribeAsync(string modelPath, byte[] pcm, string language, CancellationToken cancel)
    {
        await _gate.WaitAsync(cancel);
        try
        {
            return await Task.Run(async () =>
            {
                var speech = CutSilence(ToSamples(pcm));
                if (speech.Length == 0) return string.Empty;

                var builder = Load(modelPath).CreateBuilder()
                    .WithLanguage(language)
                    // Mehr Threads landen auf den langsamen Kernen und bremsen alle anderen aus
                    .WithThreads(Math.Clamp(Environment.ProcessorCount, 1, 4));
                // Ohne Vorgabe mischt Whisper Kurz- und Langzeichen; zBoard schreibt Kurzzeichen
                if (language == "zh") builder = builder.WithPrompt("以下是普通话的句子。");
                await using var processor = builder.Build();

                var segments = new List<string>();
                await foreach (var segment in processor.ProcessAsync(speech, cancel)) segments.Add(segment.Text);
                return TranscriptCleanup.Join(segments);
            }, cancel);
        }
        finally
        {
            KeepForAWhile();
            _gate.Release();
        }
    }

    public static float[] ToSamples(ReadOnlySpan<byte> pcm)
    {
        var samples = new float[pcm.Length / 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = BinaryPrimitives.ReadInt16LittleEndian(pcm[(2 * i)..]) / 32768f;
        return samples;
    }

    float[] CutSilence(float[] samples)
    {
        using var factory = WhisperVadFactory.FromPath(_vadPath);
        using var vad = factory.CreateBuilder()
            .WithThreshold(0.5f)
            .WithMinSpeechDuration(TimeSpan.FromMilliseconds(250))
            .WithMinSilenceDuration(TimeSpan.FromMilliseconds(300))
            .Build();
        return SpeechCompaction.Cut(samples, SampleRate, vad.DetectSpeech(samples).Select(s => (s.Start, s.End)));
    }

    WhisperFactory Load(string path)
    {
        if (_factory != null && _factoryPath == path) return _factory;
        Unload();
        _factory = WhisperFactory.FromPath(path);
        _factoryPath = path;
        return _factory;
    }

    void Unload()
    {
        _factory?.Dispose();
        _factory = null;
        _factoryPath = null;
    }

    void KeepForAWhile() => _idle.Change(IdleTime, Timeout.InfiniteTimeSpan);

    /// <summary>Gibt den Speicher frei, wenn gerade nichts erkannt wird.</summary>
    public void ReleaseIfUnused()
    {
        if (!_gate.Wait(0)) return;
        try
        {
            Unload();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _idle.Dispose();
        Unload();
    }
}
