using Android.Widget;
using ZBoard.Plugins;

namespace ZBoard.Ime;

/// <summary>
/// Nächste Antwort vorlesen: Nach einem Diktat bekommt ein eingeschaltetes Vorlese-Plugin (zBoard Reader) den diktierten
/// Text und den Namen der App. Alles Weitere, auch das Lesen des Bildschirms, macht das Plugin.
/// </summary>
public sealed partial class ZBoardImeService
{
    PluginInfo? _readerPlugin;
    bool _readerHinted;   // „noch nicht eingerichtet“ nur einmal zeigen, nicht nach jedem Diktat

    void ArmReader(string text)
    {
        string? package = CurrentInputEditorInfo?.PackageName;
        if (_readerPlugin is { } plugin && package != null && !_profile.IsPassword) _ = ArmReaderAsync(plugin, package, text);
    }

    async Task ArmReaderAsync(PluginInfo plugin, string package, string text)
    {
        try
        {
            _pluginClient ??= new PluginClient(this);
            string? error = await _pluginClient.ArmReaderAsync(plugin, package, text, _language);
            if (error == null || _readerHinted) return;
            _readerHinted = true;
            Toast.MakeText(this, error, ToastLength.Long)!.Show();
        }
        catch (Java.Lang.Exception e)
        {
            Android.Util.Log.Warn("zBoard", $"Vorlesen: {e.Message}");
        }
    }

    void StopReader()
    {
        if (_readerPlugin is { } plugin) _ = StopReaderAsync(plugin);
    }

    async Task StopReaderAsync(PluginInfo plugin)
    {
        try
        {
            _pluginClient ??= new PluginClient(this);
            await _pluginClient.StopReaderAsync(plugin);
        }
        catch (Java.Lang.Exception e)
        {
            Android.Util.Log.Warn("zBoard", $"Vorlesen: {e.Message}");
        }
    }

#if DEBUG || ZBOARD_TESTHOOKS
    static ZBoardImeService? s_testInstance;

    /// <summary>Nur für den Emulator-Test: so tun, als hätte die Spracherkennung diesen Text geliefert.</summary>
    internal static void DictateForTest(string text)
    {
        if (s_testInstance is not { } service) return;
        service._voiceActive = true;
        service._voicePrefix = string.Empty;
        service.OnVoiceFinal(text);
    }
#endif
}
