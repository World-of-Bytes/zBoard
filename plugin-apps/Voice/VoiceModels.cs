namespace ZBoard.Voice;

/// <summary>Ein Whisper-Modell zum Herunterladen.</summary>
/// <param name="Bytes">Ungefähre Größe, für Anzeige und Speicherplatz.</param>
/// <param name="Sha1">Prüfsumme aus der Modellliste von whisper.cpp, soweit dort angegeben.</param>
public sealed record VoiceModel(string Id, string Name, string File, long Bytes, string? Sha1)
{
    public string Url => "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/" + File;

    /// <summary>Weniger kann kein vollständiges Modell sein.</summary>
    public long MinBytes => Bytes / 10 * 9;
}

public static class VoiceModels
{
    /// <summary>Für Smartphones geeignete Modelle, empfohlenes zuerst. Größere wären zu langsam.</summary>
    public static readonly IReadOnlyList<VoiceModel> All =
    [
        new("small", "Whisper small", "ggml-small-q5_1.bin", 190_085_487, null),
        new("base", "Whisper base", "ggml-base.bin", 147_951_465, "465707469ff3a37a2b9b8d8f89f2f99de7299dac"),
    ];

    /// <summary>Kennung am Dateianfang („ggml“, little-endian): fängt z. B. gespeicherte Fehlerseiten ab.</summary>
    public static bool HasModelHeader(ReadOnlySpan<byte> start) => start.StartsWith("lmgg"u8);

    /// <summary>Die Sprachen von zBoard; Whisper benutzt dieselben Kennungen.</summary>
    static readonly HashSet<string> Languages =
        ["de", "en", "fr", "es", "it", "nl", "pl", "cs", "hu", "ro", "tr", "vi", "el", "ru", "uk", "bg", "ar", "zh"];

    public static bool Supports(string language) => Languages.Contains(language);
}
