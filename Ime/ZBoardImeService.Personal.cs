using Android.Widget;
using ZBoard.Localization;
using ZBoard.Suggestions;

namespace ZBoard.Ime;

/// <summary>
/// Persönliches Wörterbuch wie bei Gboard (Einstellungen → Wörterbuch): Eigene Wörter schlägt die Leiste beim Tippen
/// vor und die Autokorrektur lässt sie stehen bzw. setzt die gespeicherte Schreibweise ein ("zboard" → "zBoard").
/// Zu einem getippten Kürzel zeigt die Leiste den hinterlegten Text ("mfg" → "Mit freundlichen Grüßen"); eingesetzt
/// wird er wie bei Gboard erst durch Antippen.
/// </summary>
public sealed partial class ZBoardImeService
{
    const int ShortcutDisplayLength = 32;

    PersonalDictionary _personal = PersonalDictionary.Empty;
    string _personalRaw = string.Empty;

    /// <summary>Angetipptes unbekanntes Wort, das die Leiste zum Aufnehmen ins Wörterbuch anbietet.</summary>
    string? _pendingPersonalWord;

    /// <summary>Beim Öffnen der Tastatur: Wörterbuch aus den Einstellungen übernehmen, wenn es sich geändert hat.</summary>
    void StartPersonal()
    {
        string raw = _settings.PersonalDictionary;
        if (raw == _personalRaw) return;
        _personalRaw = raw;
        _personal = PersonalDictionary.Parse(raw);
    }

    static string ShortenForBar(string text) =>
        text.Length <= ShortcutDisplayLength ? text : text[..(ShortcutDisplayLength - 1)] + "…";

    /// <summary>
    /// Vorschläge aus dem persönlichen Wörterbuch zum Wort in Bearbeitung. false: nichts Passendes, die normalen
    /// Vorschläge gelten.
    /// </summary>
    bool ShowPersonalSuggestions(string typed)
    {
        if (_suggestionBar == null || _personal.Entries.Count == 0) return false;

        string? own = _personal.Word(typed);
        var expansions = _personal.Expansions(typed);
        var completions = _personal.Completions(typed, 2);
        if (own == null && expansions.Count == 0 && completions.Count == 0) return false;

        var result = Engine?.Suggest(typed, SentenceContext(), touches: Touches()) ?? SuggestionResult.Empty;
        _currentSuggestions = result;

        // Fett ist nur, was die Leertaste einsetzt: die gespeicherte Schreibweise eines eigenen Worts
        bool corrects = own != null && own != typed && _settings.AutoCorrect && _profile.AllowAutocorrect && !InUrlOrAddress();
        var slots = new List<SuggestionSlot>();
        if (own != null) slots.Add(new SuggestionSlot(own, own, corrects, false));
        foreach (var text in expansions)
        {
            if (slots.All(s => s.Word != text)) slots.Add(new SuggestionSlot(ShortenForBar(text), text, false, false, IsShortcut: true));
        }

        foreach (var word in completions)
        {
            // Ein einzelnes Wort verhält sich wie jeder Vorschlag; ein Text mit Leerzeichen wird nur eingesetzt
            if (slots.All(s => s.Word != word)) slots.Add(new SuggestionSlot(ShortenForBar(word), word, false, false, IsShortcut: word.Contains(' ')));
        }

        string? other = result.Candidates.FirstOrDefault(c => c != typed && slots.All(s => s.Word != c));
        var otherSlot = other == null ? null : new SuggestionSlot(other, other, false, false);

        // Links wie gewohnt das Getippte in Anführungszeichen – außer es ist selbst das eigene Wort in der Mitte
        var left = own == typed ? otherSlot : new SuggestionSlot($"„{typed}“", typed, false, true);
        var right = slots.Count > 1 ? slots[1] : own == typed ? null : otherSlot;
        _suggestionBar.SetSlots(left, slots[0], right);
        return true;
    }

    /// <summary>Text eines Kürzels (oder ein eigener Text mit Leerzeichen) angetippt: ersetzt das Wort in Bearbeitung.</summary>
    void PickShortcut(SuggestionSlot slot)
    {
        var ic = Ic;
        if (ic == null) return;
        MarkEdit();
        string tail = WordTail;
        ic.BeginBatchEdit();
        if (tail.Length > 0) ic.DeleteSurroundingText(0, tail.Length); // Rest des angetippten Worts gehört dazu
        ic.CommitText(J(slot.Word + " "), 1);
        ic.EndBatchEdit();
        _composing.Clear();
        _wordTail = string.Empty;
        _glideActive = false;
        _lastCorrection = null;
        _restoredWord = null;
        _lastSpaceCommit = null;
        _autoSpaceInserted = true;
        _currentSuggestions = SuggestionResult.Empty;
        UpdateAutoShift();
        UpdateSuggestions();
    }

    // ---------- Ins Wörterbuch aufnehmen (wie Gboard) ----------

    /// <summary>
    /// Lohnt es sich, <paramref name="word"/> zum Aufnehmen anzubieten? Nur ein einzelnes Wort, das weder im persönlichen
    /// Wörterbuch steht noch einer aktiven Sprache bekannt ist, und nicht in Passwortfeldern oder wenn die App das
    /// Lernen untersagt (Inkognito).
    /// </summary>
    bool CanOfferPersonal(string word)
    {
        if (_profile.IsPassword || _profile.NoPersonalizedLearning || IsChinese) return false;
        if (word.Length < 2 || word.Length > PersonalDictionary.MaxWordLength || !word.Any(char.IsLetter)) return false;
        if (!word.All(c => char.IsLetterOrDigit(c) || c is '-' or '\'' or '’' or '.')) return false;
        if (_personal.Word(word) != null) return false;
        var engine = Engine;
        return engine != null && !engine.Knows(word) && !engine.Knows(word.ToLowerInvariant());
    }

    /// <summary>Nach dem Antippen des Getippten: Die Leiste bietet an, das Wort ins persönliche Wörterbuch aufzunehmen.</summary>
    void OfferPersonal(string word)
    {
        if (_suggestionBar == null) return;
        _pluginChoices = [];
        _choicesAreUndo = false;
        _pendingPersonalWord = word;
        _suggestionBar.SetChoices([L.T($"＋ „{word}“ ins Wörterbuch", $"＋ Add “{word}” to dictionary")]);
    }

    void AddPendingPersonal()
    {
        string? word = _pendingPersonalWord;
        _pendingPersonalWord = null;
        if (word != null && PersonalDictionary.Normalize(word, null) is { } entry)
        {
            var dictionary = PersonalDictionary.Parse(_settings.PersonalDictionary).With(entry);
            string raw = dictionary.Serialize();
            _settings.PersonalDictionary = raw;
            _personalRaw = raw;
            _personal = dictionary;
            Toast.MakeText(this, L.T($"„{word}“ ins Wörterbuch aufgenommen", $"Added “{word}” to dictionary"), ToastLength.Short)!.Show();
        }

        UpdateSuggestions();
    }
}
