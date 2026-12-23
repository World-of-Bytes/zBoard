namespace ZBoard.Voice;

/// <summary>
/// Schneidet Stille aus einer Aufnahme, bevor sie an Whisper geht: In Pausen erfindet Whisper gern Text
/// („Untertitel im Auftrag des ZDF“), ohne sie wird es genauer und schneller.
/// </summary>
public static class SpeechCompaction
{
    /// <summary>Rand vor und nach jedem Sprachabschnitt, damit keine Silben abgeschnitten werden.</summary>
    public static readonly TimeSpan Padding = TimeSpan.FromMilliseconds(200);

    /// <summary>Stille zwischen zwei Abschnitten im geschnittenen Audio (Satzgrenze für Whisper).</summary>
    public static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(300);

    /// <summary>Abschnitte, die nach dem Rand weniger weit auseinanderliegen, werden zusammengelegt.</summary>
    public static readonly TimeSpan MergeBelow = TimeSpan.FromMilliseconds(600);

    /// <param name="speech">Sprachabschnitte (beliebige Reihenfolge, dürfen überlappen).</param>
    /// <returns>Geschnittenes Audio; leer, wenn nicht gesprochen wurde.</returns>
    public static float[] Cut(ReadOnlySpan<float> samples, int sampleRate, IEnumerable<(TimeSpan Start, TimeSpan End)> speech)
    {
        int Samples(TimeSpan t) => (int)Math.Round(t.TotalSeconds * sampleRate);
        int padding = Samples(Padding), merge = Samples(MergeBelow), gap = Samples(Gap);

        var ranges = new List<(int Start, int End)>();
        foreach (var (from, to) in speech.OrderBy(s => s.Start))
        {
            int start = Math.Clamp(Samples(from) - padding, 0, samples.Length);
            int end = Math.Clamp(Samples(to) + padding, 0, samples.Length);
            if (end <= start) continue;
            if (ranges.Count > 0 && start - ranges[^1].End < merge) ranges[^1] = (ranges[^1].Start, Math.Max(ranges[^1].End, end));
            else ranges.Add((start, end));
        }

        var output = new float[ranges.Sum(r => r.End - r.Start) + Math.Max(0, ranges.Count - 1) * gap];
        int position = 0;
        foreach (var (start, end) in ranges)
        {
            if (position > 0) position += gap; // Stille (Nullen)
            samples[start..end].CopyTo(output.AsSpan(position));
            position += end - start;
        }

        return output;
    }
}
