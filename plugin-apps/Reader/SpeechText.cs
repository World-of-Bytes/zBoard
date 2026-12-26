namespace ZBoard.Reader;

/// <summary>Die Sprachausgabe nimmt nur begrenzt lange Texte an: an Satzenden teilen. Ohne Android-Abhängigkeiten.</summary>
public static class SpeechText
{
    public static IReadOnlyList<string> Split(string text, int maxLength)
    {
        var parts = new List<string>();
        text = text.Trim();
        while (text.Length > maxLength)
        {
            int cut = text.LastIndexOfAny(['.', '!', '?', '\n', '。', '！', '？'], maxLength - 1) + 1;
            if (cut < maxLength / 2) cut = text.LastIndexOf(' ', maxLength - 1) + 1;
            if (cut <= 0) cut = char.IsHighSurrogate(text[maxLength - 1]) ? maxLength - 1 : maxLength;
            parts.Add(text[..cut].Trim());
            text = text[cut..].Trim();
        }

        if (text.Length > 0) parts.Add(text);
        return parts;
    }
}
