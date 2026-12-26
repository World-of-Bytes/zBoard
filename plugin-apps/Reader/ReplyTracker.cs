using System.Text.RegularExpressions;

namespace ZBoard.Reader;

/// <summary>Text auf dem Bildschirm mit senkrechter Lage in Pixeln.</summary>
public readonly record struct ScreenText(string Text, int Top, int Bottom);

/// <summary>Was gerade in der App zu sehen ist. <paramref name="Input"/>: Inhalt des Eingabefelds, sonst <c>null</c>.</summary>
public sealed record ScreenSnapshot(IReadOnlyList<ScreenText> Texts, string? Input);

public enum ReplyPhase
{
    /// <summary>Diktiert, aber noch nicht abgeschickt.</summary>
    Dictated,

    /// <summary>Die eigene Nachricht steht im Verlauf, die Antwort fehlt noch.</summary>
    Sent,

    /// <summary>Die Antwort erscheint (bei KI-Chats Stück für Stück).</summary>
    Answering,

    Done,
}

/// <summary>
/// Findet nach einem Diktat die nächste Antwort: Zuerst muss der diktierte Text als Nachricht im Verlauf auftauchen,
/// danach gilt neuer Text darunter als Antwort. Vorgelesen wird, sobald sich die Antwort <see cref="QuietMs"/> lang nicht
/// mehr ändert; wächst sie danach weiter, folgt nur der Rest. Ohne Android-Abhängigkeiten, damit es Unit-Tests gibt.
/// </summary>
public sealed partial class ReplyTracker(string dictated, long now)
{
    /// <summary>So lange muss die Antwort unverändert sein.</summary>
    public const long QuietMs = 2000;

    /// <summary>So lange nach der letzten Änderung wird noch auf eine Fortsetzung gewartet.</summary>
    public const long ContinueMs = 10_000;

    /// <summary>So lange warten wir auf das Abschicken und dann noch einmal auf die Antwort.</summary>
    public const long WaitMs = 10 * 60_000;

    const int KeyLength = 60;

    readonly List<string> _spoken = [];
    readonly HashSet<string> _typed = [];   // weitere eigene Nachrichten, die inzwischen getippt wurden
    List<string> _answer = [];
    Dictionary<string, int> _before = [];
    string _own = Normalize(dictated);
    int _ownBefore;
    bool _started;
    long _phaseSince = now;
    long _changedAt;

    public ReplyPhase Phase { get; private set; } = ReplyPhase.Dictated;

    /// <summary>
    /// Neuer Stand des Bildschirms; <c>null</c>, wenn die App gerade nicht im Vordergrund ist. Ergebnis: Text, der jetzt
    /// vorgelesen werden soll, sonst <c>null</c>.
    /// </summary>
    public string? Update(ScreenSnapshot? screen, long now)
    {
        switch (Phase)
        {
            case ReplyPhase.Dictated or ReplyPhase.Sent when now - _phaseSince > WaitMs:
            case ReplyPhase.Answering when now - _changedAt > ContinueMs && AllSpoken():
                Phase = ReplyPhase.Done;
                break;
        }

        if (Phase == ReplyPhase.Done || screen == null) return null;

        if (Phase == ReplyPhase.Dictated)
        {
            // Der ganze Feldinhalt wird die Nachricht, auch wenn der Nutzer das Diktat noch ändert. Anderer Text im Feld
            // ist ein Platzhalter, den manche Apps nach dem Senden als Inhalt melden.
            string input = Normalize(screen.Input ?? string.Empty);
            bool drafting = input.Length > 0 && (_own.Length == 0 || IsEdited(_own, input));
            if (drafting || !_started)
            {
                if (drafting) _own = input;
                _started = true;
                _before = Count(screen.Texts);
                _ownBefore = screen.Texts.Count(IsOwn);
                return null;
            }

            if (_own.Length == 0 || screen.Texts.Count(IsOwn) <= _ownBefore) return null;
            Phase = ReplyPhase.Sent;
            _phaseSince = now;
        }

        if (!string.IsNullOrWhiteSpace(screen.Input)) _typed.Add(Normalize(screen.Input));
        var current = Answer(screen.Texts);
        if (current != null && !current.SequenceEqual(_answer))
        {
            _answer = current;
            _changedAt = now;
            Phase = _answer.Count > 0 || _spoken.Count > 0 ? ReplyPhase.Answering : ReplyPhase.Sent;
        }

        if (Phase != ReplyPhase.Answering || now - _changedAt < QuietMs) return null;
        var fresh = _answer.Select(Unspoken).Where(t => t.Length > 0).ToList();
        if (fresh.Count == 0) return null;
        _spoken.AddRange(_answer.Where(t => !_spoken.Contains(t)));
        return string.Join("\n", fresh);
    }

    bool AllSpoken() => _answer.All(t => Unspoken(t).Length == 0);

    /// <summary>Der Teil von <paramref name="text"/>, der noch nicht vorgelesen wurde.</summary>
    string Unspoken(string text)
    {
        string? known = _spoken.Where(s => text.StartsWith(s, StringComparison.Ordinal)).MaxBy(s => s.Length);
        return known == null ? text : text[known.Length..].Trim();
    }

    /// <summary>Texte der Antwort von oben nach unten; <c>null</c>, wenn nicht zu erkennen ist, wo sie steht.</summary>
    List<string>? Answer(IReadOnlyList<ScreenText> texts)
    {
        var ordered = texts.OrderBy(t => t.Top).ToList();
        int own = ordered.FindLastIndex(IsOwn);
        if (own >= 0)
        {
            int bottom = ordered[own].Bottom;
            var left = new Dictionary<string, int>(_before);
            var result = new List<string>();
            foreach (var item in ordered)
            {
                string text = item.Text.Trim();
                // Schon vorher sichtbar (Hinweise, ältere Nachrichten): so oft überspringen, wie es dastand
                if (left.TryGetValue(text, out int count) && count > 0)
                {
                    left[text] = count - 1;
                    continue;
                }

                if (item.Top >= bottom && IsAnswer(text)) result.Add(text);
            }

            return result;
        }

        // Eigene Nachricht aus dem Bild gerutscht: nur weiter, wenn ein bekanntes Stück der Antwort zu sehen ist
        var visible = ordered.Select(t => t.Text.Trim()).ToList();
        int start = visible.FindIndex(t => _answer.Exists(a => t.StartsWith(a, StringComparison.Ordinal)));
        if (start < 0) return null;
        int from = _answer.FindIndex(a => visible[start].StartsWith(a, StringComparison.Ordinal));
        var merged = _answer[..from];
        merged.AddRange(visible.Skip(start).Where(t => IsAnswer(t) && !_before.ContainsKey(t)));
        return merged;
    }

    bool IsAnswer(string text) => !IsNoise(text) && !_typed.Contains(Normalize(text));

    bool IsOwn(ScreenText item)
    {
        if (_own.Length == 0) return false;
        string text = Normalize(item.Text);
        // Etwas Luft für „Du:“, Uhrzeit und Lesebestätigung im selben Element
        return text.Length <= _own.Length + 40 && ContainsWords(text, Key(_own));
    }

    /// <summary>Ist <paramref name="now"/> eine Bearbeitung von <paramref name="before"/>? Anfang und Ende zusammen müssen zur Hälfte gleich sein.</summary>
    static bool IsEdited(string before, string now)
    {
        if (now.Contains(before, StringComparison.Ordinal) || before.StartsWith(now, StringComparison.Ordinal)) return true;
        int shorter = Math.Min(before.Length, now.Length);
        int start = before.AsSpan().CommonPrefixLength(now);
        int end = 0;
        while (end < shorter - start && before[^(end + 1)] == now[^(end + 1)]) end++;
        return (start + end) * 2 >= shorter;
    }

    static bool ContainsWords(string text, string part)
    {
        for (int i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + 1, StringComparison.Ordinal))
        {
            int end = i + part.Length;
            bool cut = part.Length == KeyLength;
            if ((i == 0 || !char.IsLetterOrDigit(text[i - 1])) && (cut || end == text.Length || !char.IsLetterOrDigit(text[end]))) return true;
        }

        return false;
    }

    static string Key(string text) => text.Length <= KeyLength ? text : text[..KeyLength];

    static Dictionary<string, int> Count(IReadOnlyList<ScreenText> texts) =>
        texts.GroupBy(t => t.Text.Trim()).ToDictionary(g => g.Key, g => g.Count());

    static string Normalize(string text) => Spaces().Replace(text, " ").Trim().ToLowerInvariant();

    static readonly HashSet<string> Status = new(StringComparer.OrdinalIgnoreCase)
    {
        "gesendet", "zugestellt", "gelesen", "online", "heute", "gestern", "jetzt", "gerade eben", "neue nachrichten",
        "sent", "delivered", "read", "seen", "today", "yesterday", "now", "just now", "new messages",
    };

    /// <summary>Uhrzeiten, Lesebestätigungen und Zwischenstände wie „Schreibt …“ gehören nicht zur Antwort.</summary>
    public static bool IsNoise(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || Status.Contains(text) || Time().IsMatch(text)) return true;
        bool waiting = text.EndsWith('…') || text.EndsWith("...", StringComparison.Ordinal);
        return waiting && text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 5;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^\d{1,2}[:.]\d{2}(\s?[AaPp]\.?[Mm]\.?)?$")]
    private static partial Regex Time();
}
