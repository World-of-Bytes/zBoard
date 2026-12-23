using System.Buffers.Binary;
using Android.Media;
using Android.OS;

namespace ZBoard.Speech;

/// <summary>
/// Nimmt für ein Spracherkennungs-Plugin auf: 16 kHz, mono, PCM16, nur im Arbeitsspeicher. Endet von selbst, wenn
/// nicht mehr gesprochen wird. <paramref name="finished"/> kommt auf dem Hauptthread, nach <see cref="Cancel"/> nicht mehr.
/// </summary>
public sealed class VoiceRecorder(Action<EndpointState, byte[]> finished)
{
    public const int SampleRate = 16_000;
    const int BlockSamples = SampleRate / 10;

    volatile bool _stop;
    volatile bool _cancelled;

    /// <summary>Startet die Aufnahme; false, wenn das Mikrofon nicht zu bekommen ist.</summary>
    public bool Start(int maxSeconds)
    {
        AudioRecord? record = null;
        try
        {
            int minimum = AudioRecord.GetMinBufferSize(SampleRate, ChannelIn.Mono, Encoding.Pcm16bit);
            if (minimum <= 0) return false;
            record = new AudioRecord(AudioSource.VoiceRecognition, SampleRate, ChannelIn.Mono, Encoding.Pcm16bit,
                Math.Max(minimum, SampleRate * 2));
            if (record.State != State.Initialized) throw new Java.Lang.IllegalStateException("AudioRecord");
            record.StartRecording();
            if (record.RecordingState != RecordState.Recording) throw new Java.Lang.IllegalStateException("AudioRecord");
        }
        catch (Java.Lang.Exception)
        {
            record?.Release();
            return false;
        }

        _ = Task.Factory.StartNew(() => Run(record, maxSeconds), TaskCreationOptions.LongRunning);
        return true;
    }

    /// <summary>Beendet die Aufnahme und liefert das bisher Gesprochene.</summary>
    public void Stop() => _stop = true;

    /// <summary>Verwirft die Aufnahme.</summary>
    public void Cancel()
    {
        _cancelled = true;
        _stop = true;
    }

    void Run(AudioRecord record, int maxSeconds)
    {
        var endpointer = new SpeechEndpointer(SampleRate, maxSeconds);
        var state = EndpointState.Listening;
        var block = new short[BlockSamples];
        var pcm = new MemoryStream();
        var bytes = new byte[BlockSamples * 2];
        try
        {
            while (!_stop && state == EndpointState.Listening)
            {
                int read = record.Read(block, 0, block.Length);
                if (read < 0) break; // Mikrofon weg (z. B. Anruf): Bisheriges verwenden
                for (int i = 0; i < read; i++) BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), block[i]);
                pcm.Write(bytes, 0, read * 2);
                state = endpointer.Add(block.AsSpan(0, read));
            }

            record.Stop();
        }
        catch (Java.Lang.Exception)
        {
            // wie oben: Bisheriges verwenden
        }
        finally
        {
            record.Release();
        }

        if (_cancelled) return;
        // Von Hand beendet (oder Mikrofon weg): entscheidend ist, ob etwas zu hören war
        if (state == EndpointState.Listening) state = endpointer.HeardSpeech ? EndpointState.Finished : EndpointState.NoSpeech;
        using var handler = new Handler(Looper.MainLooper!);
        handler.Post(() =>
        {
            if (!_cancelled) finished(state, pcm.ToArray());
        });
    }
}
