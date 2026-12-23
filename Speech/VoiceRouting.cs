namespace ZBoard.Speech;

/// <summary>Was die Offline-Erkennung des Systems für eine Sprache leistet.</summary>
public enum OfflineSupport
{
    /// <summary>Nicht abfragbar (vor Android 13) oder keine brauchbare Antwort: ausprobieren.</summary>
    Unknown,
    Installed,

    /// <summary>Das System kennt die Sprache, ihr Sprachpaket fehlt aber noch (oder wird gerade geladen).</summary>
    Downloadable,
    Unsupported,
}

/// <summary>Womit die Spracheingabe arbeitet.</summary>
public enum VoiceRoute
{
    /// <summary>Kein brauchbarer Erkenner.</summary>
    None,
    SystemOffline,
    SystemOnline,

    /// <summary>Spracherkennungs-Plugin (zBoard Voice).</summary>
    Plugin,
}

/// <summary>
/// Wählt den Erkenner für die Spracheingabe: zuerst die Offline-Erkennung des Systems. Kann sie die Sprache nicht
/// (sofort), übernimmt ein eingeschaltetes Spracherkennungs-Plugin. Ohne Plugin bleibt, was das System sonst bietet.
/// Ohne Android-Abhängigkeiten, damit es sich testen lässt.
/// </summary>
public static class VoiceRouting
{
    /// <param name="onDevice">Das System hat einen Erkenner auf dem Gerät (ab Android 12).</param>
    /// <param name="support">Was dieser für die Sprache leistet.</param>
    /// <param name="failedBefore">Er hat diese Sprache schon einmal abgelehnt.</param>
    /// <param name="offlineOnly">Einstellung „Nur Offline-Erkennung“.</param>
    /// <param name="online">Das System hat irgendeinen Erkennungsdienst.</param>
    /// <param name="plugin">Ein Spracherkennungs-Plugin ist eingeschaltet.</param>
    public static VoiceRoute Choose(bool onDevice, OfflineSupport support, bool failedBefore, bool offlineOnly, bool online, bool plugin)
    {
        bool usable = onDevice && !failedBefore;
        if (usable && (support is OfflineSupport.Installed or OfflineSupport.Unknown)) return VoiceRoute.SystemOffline;
        if (plugin) return VoiceRoute.Plugin;
        if (!offlineOnly && online) return VoiceRoute.SystemOnline;
        // Sprachpaket fehlt: Manche Geräte laden es beim ersten Versuch von selbst nach
        return usable && support == OfflineSupport.Downloadable ? VoiceRoute.SystemOffline : VoiceRoute.None;
    }

    /// <summary>Wertet die Sprachlisten des Systems aus. Verglichen wird nur die Sprache, nicht die Region.</summary>
    public static OfflineSupport SupportFor(string languageTag, IEnumerable<string>? installed, IEnumerable<string>? pending, IEnumerable<string>? supported)
    {
        string wanted = Primary(languageTag);
        bool any = false;
        bool Has(IEnumerable<string>? tags)
        {
            bool found = false;
            foreach (string tag in tags ?? [])
            {
                any = true;
                found |= Primary(tag) == wanted;
            }

            return found;
        }

        if (Has(installed)) return OfflineSupport.Installed;
        if (Has(pending) | Has(supported)) return OfflineSupport.Downloadable;
        return any ? OfflineSupport.Unsupported : OfflineSupport.Unknown; // leere Listen sagen nichts aus
    }

    static string Primary(string tag)
    {
        int end = tag.IndexOfAny(['-', '_']);
        string language = (end < 0 ? tag : tag[..end]).ToLowerInvariant();
        return language == "cmn" ? "zh" : language; // Mandarin meldet Google als cmn-Hans-CN
    }
}
