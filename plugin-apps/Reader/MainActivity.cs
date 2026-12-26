using Android.App;
using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using Orientation = Android.Widget.Orientation;

namespace ZBoard.Reader;

/// <summary>Einrichtung: Zustimmung zum Mitlesen, Bedienungshilfe einschalten, Stimme testen.</summary>
[Activity(
    Name = "de.World_of_Bytes.zBoard.Reader.MainActivity",
    Label = "zBoard Reader",
    MainLauncher = true,
    Exported = true,
    Theme = "@android:style/Theme.DeviceDefault.Light")]
public sealed class MainActivity : Activity
{
    TextView _status = null!;
    Button _consent = null!;
    AlertDialog? _dialog;
    Speaker? _speaker;
    bool _asked;

    static string T(string german, string english) => Java.Util.Locale.Default.Language == "de" ? german : english;

    int Dp(float value) => (int)(value * Resources!.DisplayMetrics!.Density);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
#if DEBUG
        // Nur Testversion: Zustimmung für tools/emulator_test.py
        if (Intent?.GetBooleanExtra("consent", false) == true) Consent.Set(this, true);
#endif

        var content = new LinearLayout(this) { Orientation = Orientation.Vertical };
        content.SetPadding(Dp(24), Dp(24), Dp(24), Dp(24));
        var scroll = new ScrollView(this);
        scroll.SetFitsSystemWindows(true);
        scroll.AddView(content);
        SetContentView(scroll);

        content.AddView(Text("zBoard Reader", 28));
        content.AddView(Text(T(
            "Sprechen und zuhören: Diktierst du mit zBoard eine Nachricht und schickst sie ab, liest zBoard Reader die nächste "
            + "Antwort in dieser App vor, in Messengern und in KI-Chats.",
            "Speak and listen: when you dictate a message with zBoard and send it, zBoard Reader reads the next answer in that "
            + "app aloud, in messengers and AI chats."), 15));

        _status = Text(string.Empty, 15);
        content.AddView(_status);

        content.AddView(Heading(T("Einrichten", "Set up")));
        content.AddView(Text(T("1. Dem Mitlesen zustimmen.", "1. Agree to reading the screen."), 14));
        _consent = Button(string.Empty, () =>
        {
            if (Consent.Given(this))
            {
                Consent.Set(this, false);
                ReaderService.Instance?.Stop();
                ShowStatus();
            }
            else
            {
                AskConsent();
            }
        });
        content.AddView(_consent);
        content.AddView(Text(T(
            "2. „zBoard Reader“ in den Bedienungshilfen einschalten. Ist der Schalter ausgegraut, erlaube zuerst in der App-Info "
            + "über ⋮ „Eingeschränkte Einstellungen zulassen“ (nur bei Installation per APK).",
            "2. Turn on “zBoard Reader” in the accessibility settings. If the switch is greyed out, first choose ⋮ “Allow "
            + "restricted settings” in the app info (only when installed from an APK)."), 14));
        content.AddView(Button(T("Bedienungshilfen öffnen", "Open accessibility settings"), () =>
        {
            if (Consent.Given(this)) StartActivity(new Intent(Android.Provider.Settings.ActionAccessibilitySettings));
            else AskConsent();
        }));
        content.AddView(Text(T("3. zBoard-Einstellungen → Plugins → „zBoard Reader“ einschalten.",
            "3. zBoard settings → Plugins → turn on “zBoard Reader”."), 14));

        content.AddView(Heading(T("Stimme", "Voice")));
        content.AddView(Text(T("Stimme und Tempo kommen aus den Android-Einstellungen für die Sprachausgabe.",
            "Voice and speed come from Android's text-to-speech settings."), 14));
        content.AddView(Button(T("Stimme testen", "Test voice"), () =>
        {
            _speaker ??= new Speaker(this);
            _speaker.Stop();
            _speaker.Speak(T("So klingt die nächste Antwort.", "This is how the next answer will sound."), Java.Util.Locale.Default.ToLanguageTag());
        }));

        content.AddView(Heading(T("Gut zu wissen", "Good to know")));
        content.AddView(Text(T(
            "Ein neues Diktat beendet das Vorlesen. Der Chat muss dafür geöffnet bleiben. Kommt zehn Minuten lang keine "
            + "Antwort, hört zBoard Reader auf zu warten. zBoard Reader hat keine Internet-Berechtigung.",
            "Dictating again stops the reading. The chat has to stay open. If no answer arrives within ten minutes, zBoard "
            + "Reader stops waiting. zBoard Reader has no internet permission."), 14));
    }

    protected override void OnResume()
    {
        base.OnResume();
        ShowStatus();
        if (!Consent.Given(this) && !_asked) AskConsent();
    }

    protected override void OnDestroy()
    {
        _dialog?.Dismiss();
        _speaker?.Shutdown();
        base.OnDestroy();
    }

    /// <summary>Hinweis vor der Nutzung der Bedienungshilfe, mit ausdrücklicher Zustimmung (Vorgabe von Google Play).</summary>
    void AskConsent()
    {
        if (_dialog?.IsShowing == true) return;
        _asked = true;
        _dialog = new AlertDialog.Builder(this)
            .SetTitle(T("Darf zBoard Reader mitlesen?", "May zBoard Reader read the screen?"))!
            .SetMessage(T(
                "zBoard Reader nutzt die Bedienungshilfen von Android (AccessibilityService API), um die nächste Antwort "
                + "vorzulesen.\n\n"
                + "• Gelesen wird der sichtbare Text der App, in die du gerade mit zBoard diktiert hast, auch Nachrichten anderer.\n"
                + "• Gelesen wird nur nach einem Diktat, bis die Antwort vorgelesen ist, höchstens je zehn Minuten auf das "
                + "Abschicken und auf die Antwort.\n"
                + "• Der Text geht nur an die Sprachausgabe deines Geräts. zBoard Reader speichert ihn nicht und gibt ihn sonst "
                + "nicht weiter.\n\n"
                + "Du kannst die Zustimmung hier jederzeit zurücknehmen.",
                "zBoard Reader uses Android's accessibility features (AccessibilityService API) to read the next answer "
                + "aloud.\n\n"
                + "• It reads the visible text of the app you have just dictated into with zBoard, including other people's messages.\n"
                + "• It only reads after you dictate, until the answer has been read aloud, waiting at most ten minutes each for "
                + "you to send and for the answer.\n"
                + "• The text only goes to your device's text-to-speech. zBoard Reader does not store it or share it with "
                + "anyone else.\n\n"
                + "You can withdraw your consent here at any time."))!
            .SetPositiveButton(T("Zustimmen", "Agree"), (_, _) =>
            {
                Consent.Set(this, true);
                ShowStatus();
            })!
            .SetNegativeButton(T("Nicht jetzt", "Not now"), (_, _) => { })!
            .SetCancelable(false)!
            .Show();
    }

    void ShowStatus()
    {
        bool consent = Consent.Given(this), running = ReaderService.Instance != null;
        _consent.Text = consent ? T("Zustimmung zurücknehmen", "Withdraw consent") : T("Hinweis lesen und zustimmen", "Read the notice and agree");
        _status.Text = !consent ? T("Noch aus: Die Zustimmung fehlt.", "Still off: consent is missing.")
            : !running ? T("Noch aus: Die Bedienungshilfe ist nicht eingeschaltet.", "Still off: the accessibility service is not turned on.")
            : T("Bereit. Schalte das Plugin noch in zBoard ein, falls nicht geschehen.", "Ready. Turn the plugin on in zBoard if you haven't yet.");
    }

    Button Button(string text, Action onClick)
    {
        var button = new Button(this) { Text = text };
        button.SetAllCaps(false);
        button.Click += (_, _) => onClick();
        return button;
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
