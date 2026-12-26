#if DEBUG || ZBOARD_TESTHOOKS
using Android.App;
using Android.OS;
using Android.Text;
using Android.Views;
using Android.Widget;

namespace ZBoard.Testing;

/// <summary>
/// Nur in Debug-Builds: ein einzelnes Eingabefeld, in das der Emulator-Test (tools/emulator_test.py) tippt.
/// Mit dem Extra <c>search=true</c> verhält sich das Feld wie eine Suchleiste mit eigener Vorschlagsliste
/// (NO_SUGGESTIONS + AUTO_COMPLETE, Enter = Suchen), wie z. B. in der Google-App. Weitere Extras stehen unten.
/// </summary>
[Activity(
    Name = "de.World_of_Bytes.zBoard.TypingTestActivity",
    Label = "zBoard Test",
    Exported = true,
    WindowSoftInputMode = SoftInput.StateAlwaysVisible | SoftInput.AdjustResize)]
public sealed class TypingTestActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        bool search = Intent?.GetBooleanExtra("search", false) == true;
        var field = new EditText(this)
        {
            InputType = search
                ? InputTypes.ClassText | InputTypes.TextFlagNoSuggestions | InputTypes.TextFlagAutoComplete
                : InputTypes.ClassText | InputTypes.TextFlagCapSentences,
            ImeOptions = search ? Android.Views.InputMethods.ImeAction.Search : Android.Views.InputMethods.ImeAction.Unspecified,
            ContentDescription = "zboard-testfeld",
            Hint = search ? "Suchen" : "Testfeld",
        };
        if (search) field.SetSingleLine(true);

        // Extra password=text|number: Passwortfeld (Text) bzw. PIN-Feld (nur Ziffern)
        switch (Intent?.GetStringExtra("password"))
        {
            case "text":
                field.InputType = InputTypes.ClassText | InputTypes.TextVariationPassword;
                field.Hint = "Passwort";
                break;
            case "number":
                field.InputType = InputTypes.ClassNumber | InputTypes.NumberVariationPassword;
                field.Hint = "PIN";
                break;
        }
        // Extra personal="kürzel=Text;=Wort": persönliches Wörterbuch für den Test setzen (leer = leeren)
        if (Intent?.GetStringExtra("personal") is { } personal)
        {
            var dictionary = ZBoard.Suggestions.PersonalDictionary.Empty;
            foreach (var item in personal.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = item.IndexOf('=');
                var entry = ZBoard.Suggestions.PersonalDictionary.Normalize(eq < 0 ? item : item[(eq + 1)..], eq < 0 ? null : item[..eq]);
                if (entry != null) dictionary = dictionary.With(entry);
            }

            new ZBoard.Settings.ZBoardSettings(this).PersonalDictionary = dictionary.Serialize();
        }

        // Extra theme=image|plain, borders=true|false: Design für den Test (Bild = Farbverlauf von Blau nach Violett)
        var settings = new ZBoard.Settings.ZBoardSettings(this);
        switch (Intent?.GetStringExtra("theme"))
        {
            case "image":
                using (var bitmap = Android.Graphics.Bitmap.CreateBitmap(400, 800, Android.Graphics.Bitmap.Config.Argb8888!)!)
                {
                    var canvas = new Android.Graphics.Canvas(bitmap);
                    var paint = new Android.Graphics.Paint();
                    paint.SetShader(new Android.Graphics.LinearGradient(0, 0, 0, 800,
                        Android.Graphics.Color.ParseColor("#1A3A8F"), Android.Graphics.Color.ParseColor("#8F1A7A"),
                        Android.Graphics.Shader.TileMode.Clamp!));
                    canvas.DrawRect(0, 0, 400, 800, paint);
                    ZBoard.Keyboard.ThemeImage.SaveBitmap(this, bitmap);
                }

                settings.Theme = ZBoard.Settings.ThemeMode.Image;
                break;
            case "plain":
                ZBoard.Keyboard.ThemeImage.Delete(this);
                settings.Theme = ZBoard.Settings.ThemeMode.System;
                break;
        }

        if (Intent?.GetStringExtra("borders") is { } borders) settings.KeyBorders = borders != "false";

        // Extra languages=en,de und language=en: aktive Sprachen und aktuelles Layout (Store-Screenshots)
        if (Intent?.GetStringExtra("languages") is { } languages)
            settings.Languages = languages.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (Intent?.GetStringExtra("language") is { } language) settings.CurrentLanguage = language;

        // Extra plugins=paket1,paket2: diese Plugins freischalten (ohne den Dialog der Einstellungen)
        if (Intent?.GetStringExtra("plugins") is { } plugins)
        {
            settings.EnabledPlugins = plugins.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        }

        // Klartext fürs Log, weil Android Passwörter in der Oberfläche maskiert
        field.TextChanged += (_, _) => Android.Util.Log.Info("zBoardTest", "FIELD " + field.Text);
        SetContentView(Intent?.GetBooleanExtra("chat", false) == true ? Chat(field) : field);
        field.RequestFocus();
    }

    static string Center(View view)
    {
        var at = new int[2];
        view.GetLocationOnScreen(at);
        return $"{at[0] + view.Width / 2},{at[1] + view.Height / 2}";
    }

    /// <summary>
    /// Extra chat=true: kleiner Chat zum Test von zBoard Reader. „Diktat“ füllt das Feld wie die Spracheingabe, „Senden“
    /// stellt die Nachricht in den Verlauf; danach erscheint eine Antwort Stück für Stück wie in einem KI-Chat.
    /// </summary>
    LinearLayout Chat(EditText field)
    {
        var history = new LinearLayout(this) { Orientation = Orientation.Vertical };
        TextView Message(string text)
        {
            var view = new TextView(this) { Text = text, TextSize = 18 };
            history.AddView(view);
            return view;
        }

        Message("Alte Nachricht");
        var dictate = new Button(this) { Text = "Diktat" };
        dictate.Click += (_, _) => ZBoard.Ime.ZBoardImeService.DictateForTest("kommst du heute");
        var send = new Button(this) { Text = "Senden" };
        send.Click += async (_, _) =>
        {
            Message(field.Text ?? string.Empty);
            field.Text = string.Empty;
            var answer = Message("Schreibt …");
            await Task.Delay(3000);
            foreach (string text in new[] { "Gern,", "Gern, ich komme", "Gern, ich komme um acht." })
            {
                answer.Text = text;
                await Task.Delay(700);
            }
        };

        var chat = new LinearLayout(this) { Orientation = Orientation.Vertical };
        chat.SetFitsSystemWindows(true);
        foreach (var view in new View[] { dictate, send, field, history }) chat.AddView(view);
        chat.ViewTreeObserver!.GlobalLayout += (_, _) =>
            Android.Util.Log.Info("zBoardTest", $"CHAT Diktat@{Center(dictate)} Senden@{Center(send)}");
        return chat;
    }
}
#endif
