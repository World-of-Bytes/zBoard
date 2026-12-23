using Android.App;
using Android.Content;
using Android.OS;
using ZBoard.Plugins;

namespace ZBoard.Voice;

/// <summary>
/// Spracherkennungs-Plugin für zBoard (siehe docs/PLUGINS.md im zBoard-Repository): bekommt eine Aufnahme und
/// antwortet mit dem Text. Antwortet nur der Tastatur, die gerade als Systemtastatur ausgewählt ist. Die Aufnahme
/// bleibt im Arbeitsspeicher und wird nach dem Erkennen verworfen.
/// </summary>
[Service(Name = "de.World_of_Bytes.zBoard.Voice.PluginService", Exported = true, Label = "zBoard Voice")]
[IntentFilter(new[] { PluginContract.ServiceAction })]
[MetaData(PluginContract.MetaApiVersion, Value = "1")]
[MetaData(PluginContract.MetaVoice, Value = "true")]
public sealed class PluginService : Service
{
    // Überlebt den Dienst: zBoard bindet ihn für jede Anfrage neu, das Modell soll dazwischen geladen bleiben
    static WhisperEngine? s_engine;

    Messenger? _messenger;
    CancellationTokenSource? _recognition;

    ModelStore Store => field ??= new ModelStore(this);

    WhisperEngine Engine => s_engine ??= new WhisperEngine(Store.VadPath());

    public override IBinder? OnBind(Intent? intent)
    {
        _messenger ??= new Messenger(new IncomingHandler(this));
        return _messenger.Binder;
    }

    public override void OnDestroy()
    {
        // zBoard hat die Bindung gelöst: Wartet noch jemand auf Text, wurde abgebrochen
        _recognition?.Cancel();
        base.OnDestroy();
    }

    public override void OnTrimMemory(TrimMemory level)
    {
        base.OnTrimMemory(level);
        if (level >= TrimMemory.Background) s_engine?.ReleaseIfUnused();
    }

    static string T(string german, string english) => Java.Util.Locale.Default.Language == "de" ? german : english;

    /// <summary>Nur die aktive Systemtastatur darf das Plugin benutzen.</summary>
    bool IsActiveKeyboard(int uid)
    {
        string? current = Android.Provider.Settings.Secure.GetString(ContentResolver, Android.Provider.Settings.Secure.DefaultInputMethod);
        string? keyboard = current?.Split('/')[0];
        var packages = PackageManager?.GetPackagesForUid(uid);
        return keyboard != null && packages != null && packages.Contains(keyboard);
    }

    void Handle(Message message)
    {
        var replyTo = message.ReplyTo;
        if (replyTo == null) return;
        // Alles Nötige jetzt kopieren: die Nachricht wird nach HandleMessage wiederverwendet
        int what = message.What;
        var data = new Bundle(message.Data ?? Bundle.Empty);
        int uid = message.SendingUid;

        var reply = new Bundle();
        reply.PutInt(PluginContract.KeyRequestId, data.GetInt(PluginContract.KeyRequestId, 0));
        reply.PutInt(PluginContract.KeyApiVersion, PluginContract.ApiVersion);

        if (!IsActiveKeyboard(uid))
        {
            reply.PutString(PluginContract.KeyError, T("Nur die aktive Tastatur darf zBoard Voice nutzen.", "Only the active keyboard may use zBoard Voice."));
            Send(replyTo, what, reply);
            return;
        }

        switch (what)
        {
            case PluginContract.MsgListActions:
                // Keine Aktionen für das Puzzle-Menü: zBoard Voice arbeitet über die Mikrofontaste
                reply.PutStringArray(PluginContract.KeyActionIds, []);
                reply.PutStringArray(PluginContract.KeyActionLabels, []);
                break;

            case PluginContract.MsgVoicePrepare:
                PutState(reply, data.GetString(PluginContract.KeyLanguage) ?? "en");
                if (Store.Active is { } model) _ = WarmUp(model);
                break;

            case PluginContract.MsgVoiceRecognize:
                _ = Recognize(data, reply, replyTo, what);
                return;

            default:
                reply.PutString(PluginContract.KeyError, T("Unbekannte Anfrage.", "Unknown request."));
                break;
        }

        Send(replyTo, what, reply);
    }

    /// <summary>Trägt den Zustand ein; true, wenn erkannt werden kann.</summary>
    bool PutState(Bundle reply, string language)
    {
        string state = VoiceModels.Supports(language) ? Store.VoiceState() : PluginContract.VoiceUnsupported;
        reply.PutString(PluginContract.KeyVoiceState, state);
        string? error = state switch
        {
            PluginContract.VoiceUnsupported => T("zBoard Voice kann diese Sprache nicht.", "zBoard Voice doesn't support this language."),
            PluginContract.VoiceLoading => T("Das Sprachmodell wird noch geladen.", "The speech model is still downloading."),
            PluginContract.VoiceMissing => T("Lade zuerst ein Sprachmodell in zBoard Voice.", "Download a speech model in zBoard Voice first."),
            _ => null,
        };
        if (error != null) reply.PutString(PluginContract.KeyError, error);
        return error == null;
    }

    async Task WarmUp(VoiceModel model)
    {
        try
        {
            await Engine.WarmUpAsync(Store.PathOf(model));
        }
        catch (Exception e)
        {
            Android.Util.Log.Warn("zBoardVoice", $"Modell nicht geladen: {e.Message}"); // das Erkennen meldet es dem Nutzer
        }
    }

    async Task Recognize(Bundle data, Bundle reply, Messenger replyTo, int what)
    {
#pragma warning disable CA1422 // Variante mit Klasse erst ab Android 13
        using var audio = data.GetParcelable(PluginContract.KeyAudio) as ParcelFileDescriptor;
#pragma warning restore CA1422
        _recognition?.Cancel();
        var recognition = _recognition = new CancellationTokenSource();
        try
        {
            string language = data.GetString(PluginContract.KeyLanguage) ?? "en";
            if (PutState(reply, language) && Store.Active is { } model)
            {
                if (audio == null || data.GetInt(PluginContract.KeySampleRate, 0) != WhisperEngine.SampleRate)
                {
                    throw new InvalidDataException("Keine Aufnahme mit 16 kHz");
                }

                byte[] pcm = await Task.Run(() => ReadAudio(audio));
                reply.PutString(PluginContract.KeyText,
                    await Engine.TranscribeAsync(Store.PathOf(model), pcm, language, recognition.Token));
            }
        }
        catch (System.OperationCanceledException)
        {
            return; // zBoard wartet nicht mehr
        }
        catch (Exception e)
        {
            Android.Util.Log.Warn("zBoardVoice", $"Erkennung fehlgeschlagen: {e}");
            reply.PutString(PluginContract.KeyError, T("Erkennen ist fehlgeschlagen.", "Recognition failed."));
        }
        finally
        {
            audio?.Close();
        }

        Send(replyTo, what, reply);
    }

    static byte[] ReadAudio(ParcelFileDescriptor audio)
    {
        const int limit = PluginContract.MaxVoiceSeconds * WhisperEngine.SampleRate * 2 + WhisperEngine.SampleRate;
        using var input = new ParcelFileDescriptor.AutoCloseInputStream(audio);
        using var pcm = new MemoryStream();
        var buffer = new byte[16 * 1024];
        int read;
        while (pcm.Length < limit && (read = input.Read(buffer, 0, buffer.Length)) > 0) pcm.Write(buffer, 0, read);
        return pcm.ToArray();
    }

    static void Send(Messenger target, int what, Bundle data)
    {
        try
        {
            var message = Message.Obtain(null, what)!;
            message.Data = data;
            target.Send(message);
        }
        catch (RemoteException)
        {
            // zBoard ist inzwischen weg – nichts zu tun
        }
    }

    sealed class IncomingHandler(PluginService owner) : Handler(Looper.MainLooper!)
    {
        public override void HandleMessage(Message msg) => owner.Handle(msg);
    }
}
