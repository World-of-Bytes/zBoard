using Android.App;
using Android.Content;
using Android.OS;
using ZBoard.Plugins;

namespace ZBoard.Reader;

/// <summary>
/// Vorlese-Plugin für zBoard (siehe docs/PLUGINS.md im zBoard-Repository): zBoard meldet ein Diktat, die
/// Bedienungshilfe (<see cref="ReaderService"/>) liest dann die nächste Antwort vor. Antwortet nur der Tastatur, die
/// gerade als Systemtastatur ausgewählt ist.
/// </summary>
[Service(Name = "de.World_of_Bytes.zBoard.Reader.PluginService", Exported = true, Label = "zBoard Reader")]
[IntentFilter(new[] { PluginContract.ServiceAction })]
[MetaData(PluginContract.MetaApiVersion, Value = "1")]
[MetaData(PluginContract.MetaReader, Value = "true")]
public sealed class PluginService : Service
{
    Messenger? _messenger;

    public override IBinder? OnBind(Intent? intent)
    {
        _messenger ??= new Messenger(new IncomingHandler(this));
        return _messenger.Binder;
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

    void Answer(Message message)
    {
        var replyTo = message.ReplyTo;
        if (replyTo == null) return;
        var data = message.Data ?? Bundle.Empty!;

        var reply = new Bundle();
        reply.PutInt(PluginContract.KeyRequestId, data.GetInt(PluginContract.KeyRequestId, 0));
        reply.PutInt(PluginContract.KeyApiVersion, PluginContract.ApiVersion);

        if (!IsActiveKeyboard(message.SendingUid))
        {
            reply.PutString(PluginContract.KeyError, T("Nur die aktive Tastatur darf zBoard Reader nutzen.", "Only the active keyboard may use zBoard Reader."));
        }
        else
        {
            switch (message.What)
            {
                case PluginContract.MsgListActions:
                    // Keine Aktionen für das Puzzle-Menü: zBoard Reader arbeitet nach dem Diktat von selbst
                    reply.PutStringArray(PluginContract.KeyActionIds, []);
                    reply.PutStringArray(PluginContract.KeyActionLabels, []);
                    break;

                case PluginContract.MsgReaderArm:
                    Arm(data, reply);
                    break;

                case PluginContract.MsgReaderStop:
                    ReaderService.Instance?.Stop();
                    break;

                default:
                    reply.PutString(PluginContract.KeyError, T("Unbekannte Anfrage.", "Unknown request."));
                    break;
            }
        }

        Send(replyTo, message.What, reply);
    }

    void Arm(Bundle data, Bundle reply)
    {
        string? package = data.GetString(PluginContract.KeyPackage);
        if (!Consent.Given(this) || ReaderService.Instance is not { } reader || string.IsNullOrEmpty(package))
        {
            reply.PutString(PluginContract.KeyError, T("Zum Vorlesen fehlt noch etwas: Öffne zBoard Reader und richte ihn ein.",
                "Reading aloud isn't set up yet: open zBoard Reader to finish."));
            return;
        }

        reader.Arm(package, data.GetString(PluginContract.KeyText) ?? string.Empty, data.GetString(PluginContract.KeyLanguage) ?? "en");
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
        public override void HandleMessage(Message msg) => owner.Answer(msg);
    }
}
