using Android.App;
using Android.Content;
using Android.Net;
using Android.OS;
using Android.Views;
using Android.Widget;
using Orientation = Android.Widget.Orientation;

namespace ZBoard.Voice;

/// <summary>Einrichtung: Erklärung und Sprachmodelle (laden, wählen, löschen). Gesprochen wird in zBoard.</summary>
[Activity(
    Name = "de.World_of_Bytes.zBoard.Voice.MainActivity",
    Label = "zBoard Voice",
    MainLauncher = true,
    Exported = true,
    Theme = "@android:style/Theme.DeviceDefault.Light")]
public sealed class MainActivity : Activity
{
    const int RefreshMs = 1000;

    readonly Dictionary<VoiceModel, (TextView Status, Button Load, Button Use)> _rows = [];
    ModelStore _store = null!;
    Handler? _handler;

    static string T(string german, string english) => Java.Util.Locale.Default.Language == "de" ? german : english;

    int Dp(float value) => (int)(value * Resources!.DisplayMetrics!.Density);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _store = new ModelStore(this);

        var content = new LinearLayout(this) { Orientation = Orientation.Vertical };
        content.SetPadding(Dp(24), Dp(24), Dp(24), Dp(24));
        var scroll = new ScrollView(this);
        scroll.SetFitsSystemWindows(true);
        scroll.AddView(content);
        SetContentView(scroll);

        content.AddView(Text("zBoard Voice", 28));
        content.AddView(Text(T(
            "Spracheingabe für zBoard auf Geräten, die Sprache nicht selbst offline erkennen. Erkannt wird mit Whisper auf "
            + "dem Gerät. Internet braucht zBoard Voice nur, um einmalig ein Sprachmodell zu laden; es gilt für alle "
            + "18 Sprachen. zBoard selbst bleibt ohne Internet.",
            "Voice typing for zBoard on devices that can't recognize speech offline themselves. Recognition runs on the "
            + "device with Whisper. zBoard Voice only needs the internet to download a speech model once; it covers all "
            + "18 languages. zBoard itself stays offline."), 15));

        content.AddView(Heading(T("So geht's", "How to")));
        content.AddView(Text(T(
            "1. Hier ein Sprachmodell laden.\n"
            + "2. zBoard-Einstellungen → Plugins → „zBoard Voice“ einschalten.\n"
            + "3. In der Leiste über der Tastatur das Mikrofon antippen und sprechen. Nach einer kurzen Pause erscheint der "
            + "Text. Erkennt dein Gerät die Sprache selbst offline, benutzt zBoard weiterhin das Gerät.",
            "1. Download a speech model here.\n"
            + "2. zBoard settings → Plugins → turn on “zBoard Voice”.\n"
            + "3. Tap the microphone in the bar above the keyboard and speak. The text appears after a short pause. If your "
            + "device recognizes the language offline itself, zBoard keeps using the device."), 14));

        content.AddView(Heading(T("Sprachmodelle", "Speech models")));
        foreach (var model in VoiceModels.All) AddModel(content, model);

        content.AddView(Text(T(
            "Deine Aufnahme bleibt im Arbeitsspeicher und wird nach dem Erkennen verworfen. Die Modelle kommen von Hugging "
            + "Face; dabei sieht der Server technisch bedingt deine IP-Adresse. Whisper stammt von OpenAI (MIT-Lizenz), "
            + "zBoard Voice ist kein Produkt von OpenAI.",
            "Your recording stays in memory and is discarded after recognition. The models come from Hugging Face, whose "
            + "server necessarily sees your IP address. Whisper was created by OpenAI (MIT license); zBoard Voice is not "
            + "an OpenAI product."), 12));
    }

    protected override void OnResume()
    {
        base.OnResume();
        _handler = new Handler(Looper.MainLooper!);
        Refresh();
    }

    protected override void OnPause()
    {
        _handler?.RemoveCallbacksAndMessages(null);
        _handler = null;
        base.OnPause();
    }

    void AddModel(LinearLayout content, VoiceModel model)
    {
        long megabytes = model.Bytes / 1_000_000;
        content.AddView(Text($"{model.Name} ({megabytes} MB)", 16));
        content.AddView(Text(model.Id == "small"
            ? T("Empfohlen: gute Genauigkeit in allen Sprachen.", "Recommended: good accuracy in all languages.")
            : T("Schneller, aber ungenauer. Für ältere Geräte.", "Faster but less accurate. For older devices."), 13));

        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        var status = Text("…", 13);
        row.AddView(status, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
        var use = new Button(this) { Text = T("Verwenden", "Use") };
        use.SetAllCaps(false);
        use.Click += (_, _) =>
        {
            _store.Choose(model);
            Refresh();
        };
        row.AddView(use);
        var load = new Button(this);
        load.SetAllCaps(false);
        load.Click += (_, _) => OnLoadClicked(model);
        row.AddView(load);
        content.AddView(row);
        _rows[model] = (status, load, use);
    }

    void Refresh()
    {
        _handler?.RemoveCallbacksAndMessages(null);
        var active = _store.Active;
        bool busy = false;
        foreach (var (model, (status, load, use)) in _rows)
        {
            var current = _store.StatusOf(model);
            busy |= current.State is ModelState.Downloading or ModelState.Checking;
            status.Text = current.State switch
            {
                ModelState.Ready when model == active => T("geladen, wird verwendet", "downloaded, in use"),
                ModelState.Ready => T("geladen", "downloaded"),
                ModelState.Checking => T("wird geprüft …", "checking …"),
                ModelState.Downloading => T($"wird geladen … {current.Progress:P0}", $"downloading … {current.Progress:P0}"),
                _ => T("nicht geladen", "not downloaded"),
            };
            load.Enabled = current.State != ModelState.Checking;
            load.Text = current.State switch
            {
                ModelState.Ready => T("Löschen", "Delete"),
                ModelState.Downloading => T("Abbrechen", "Cancel"),
                _ => T("Laden", "Download"),
            };
            use.Visibility = current.State == ModelState.Ready && model != active ? ViewStates.Visible : ViewStates.Gone;
            if (ModelStore.TakeFailure(model))
            {
                Toast.MakeText(this, T("Das Laden ist fehlgeschlagen. Bitte noch einmal versuchen.", "Download failed. Please try again."), ToastLength.Long)!.Show();
            }
        }

        if (busy) _handler?.PostDelayed(Refresh, RefreshMs);
    }

    void OnLoadClicked(VoiceModel model)
    {
        if (_store.StatusOf(model).State != ModelState.Missing)
        {
            _store.Delete(model);
            Refresh();
            return;
        }

        if (!_store.HasSpaceFor(model))
        {
            Toast.MakeText(this, T("Zu wenig freier Speicher auf dem Gerät.", "Not enough free storage on the device."), ToastLength.Long)!.Show();
            return;
        }

        var connectivity = (ConnectivityManager)GetSystemService(ConnectivityService)!;
        if (!connectivity.IsActiveNetworkMetered)
        {
            Download(model, allowMetered: false);
            return;
        }

        new AlertDialog.Builder(this)
            .SetTitle(T("Kein WLAN", "No Wi-Fi"))!
            .SetMessage(T($"Das Modell ist {model.Bytes / 1_000_000} MB groß und würde dein Datenvolumen verbrauchen.",
                $"The model is {model.Bytes / 1_000_000} MB and would use your mobile data."))!
            .SetPositiveButton(T("Auf WLAN warten", "Wait for Wi-Fi"), (_, _) => Download(model, allowMetered: false))!
            .SetNegativeButton(T("Trotzdem laden", "Download anyway"), (_, _) => Download(model, allowMetered: true))!
            .Show();
    }

    void Download(VoiceModel model, bool allowMetered)
    {
        try
        {
            _store.StartDownload(model, allowMetered);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or Java.Lang.Exception)
        {
            Toast.MakeText(this, T("Laden nicht möglich: ", "Can't download: ") + e.Message, ToastLength.Long)!.Show();
        }

        Refresh();
    }

    TextView Text(string text, float size)
    {
        var view = new TextView(this) { Text = text, TextSize = size };
        view.SetPadding(0, Dp(4), Dp(8), Dp(8));
        return view;
    }

    TextView Heading(string text)
    {
        var view = Text(text, 18);
        view.SetPadding(0, Dp(20), 0, Dp(4));
        return view;
    }
}
