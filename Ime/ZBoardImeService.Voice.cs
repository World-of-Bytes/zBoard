using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Speech;
using Android.Widget;
using ZBoard.Keyboard;
using ZBoard.Localization;
using ZBoard.Plugins;
using ZBoard.Settings;
using ZBoard.Speech;

namespace ZBoard.Ime;

/// <summary>
/// Spracheingabe über den SpeechRecognizer des Systems. Bevorzugt die Erkennung auf dem Gerät (ab Android 12);
/// mit „Nur offline“ (Standard) wird nichts an einen Server geschickt. Kann das System die Sprache nicht offline
/// erkennen, nimmt zBoard selbst auf und ein Spracherkennungs-Plugin (zBoard Voice) macht daraus Text
/// (Auswahl: <see cref="VoiceRouting"/>).
/// </summary>
public sealed partial class ZBoardImeService
{
    public const string RequestMicExtra = "zboard.request_mic";

    /// <summary>
    /// So lange warten wir nach dem Ende der Aufnahme auf das Endergebnis. Manche Geräte (Offline-Erkennung)
    /// liefern danach kein OnResults mehr; dann gilt das letzte Zwischenergebnis.
    /// </summary>
    const int VoiceResultTimeoutMs = 2500;

    SpeechRecognizer? _recognizer;
    bool _voiceActive;
    bool _voiceHasPartial;
    string _voicePartial = string.Empty;  // letztes Zwischenergebnis
    bool _voiceEnded;                     // Aufnahme beendet, warten auf das Ergebnis
    Java.Lang.Runnable? _voiceTimeout;
    Handler? _voiceHandler;
    string _voicePrefix = string.Empty;   // Leerzeichen vor dem gesprochenen Text, beim Start festgelegt
    int _voiceGeneration;                 // ändert sich mit jedem Ende: späte Antworten verwerfen
    bool _voiceStarting;                  // fragt gerade das System, ob es die Sprache kann

    PluginInfo? _voicePlugin;             // eingeschaltetes Spracherkennungs-Plugin
    VoiceRecorder? _voiceRecorder;        // gesetzt, solange für das Plugin aufgenommen oder erkannt wird
    CancellationTokenSource? _voiceCancel;
    readonly HashSet<string> _voiceInstalled = [];   // Sprachen, die das System offline kann
    readonly HashSet<string> _voiceRejected = [];    // Sprachen, die es trotzdem abgelehnt hat

    void StartVoice()
    {
        if (_voiceActive)
        {
            // Antippen während „Wird erkannt …“: nicht länger warten, Zwischenergebnis übernehmen
            StopVoice(cancel: _voiceEnded);
            return;
        }

        if (CheckSelfPermission(Android.Manifest.Permission.RecordAudio) != Permission.Granted)
        {
            // Ein Tastatur-Dienst kann nicht selbst nach Berechtigungen fragen: Einstellungen übernehmen das.
            var intent = new Intent(this, typeof(SettingsActivity));
            intent.AddFlags(ActivityFlags.NewTask);
            intent.PutExtra(RequestMicExtra, true);
            StartActivity(intent);
            return;
        }

        StopReader(); // sonst nimmt das Mikrofon die vorgelesene Antwort mit auf
        if (!_voiceStarting) _ = ChooseAndStartVoice();
    }

    async Task ChooseAndStartVoice()
    {
        string language = _language;
        string tag = Layouts.LocaleTag(language);
        bool onDevice = OperatingSystem.IsAndroidVersionAtLeast(31) && SpeechRecognizer.IsOnDeviceRecognitionAvailable(this);
        var support = OfflineSupport.Unknown;
        if (_voiceInstalled.Contains(tag))
        {
            support = OfflineSupport.Installed;
        }
        else if (onDevice && !_voiceRejected.Contains(tag))
        {
            int generation = _voiceGeneration;
            _voiceStarting = true;
            support = await SystemVoiceSupport.CheckAsync(this, tag);
            _voiceStarting = false;
            if (generation != _voiceGeneration || language != _language) return; // Tastatur zu oder Sprache gewechselt
            if (support == OfflineSupport.Installed) _voiceInstalled.Add(tag);
        }

        var route = VoiceRouting.Choose(onDevice, support, _voiceRejected.Contains(tag), _settings.VoiceOfflineOnly,
            SpeechRecognizer.IsRecognitionAvailable(this), _voicePlugin != null);
        switch (route)
        {
            case VoiceRoute.Plugin:
                StartPluginVoice(_voicePlugin!);
                break;
            case VoiceRoute.None:
                Toast.MakeText(this, NoVoiceMessage(), ToastLength.Long)!.Show();
                break;
            default:
                StartSystemVoice(route == VoiceRoute.SystemOffline);
                break;
        }
    }

    string NoVoiceMessage()
    {
        if (!_profile.IsPassword && PluginRegistry.Installed(this).FirstOrDefault(p => p.CanVoice) is { } plugin)
        {
            return L.T($"Dieses Gerät erkennt die Sprache nicht offline. Schalte in den zBoard-Einstellungen unter Plugins „{plugin.Label}“ ein.",
                $"This device can't recognize this language offline. Turn on “{plugin.Label}” in the zBoard settings under Plugins.");
        }

        return _settings.VoiceOfflineOnly
            ? L.T("Dieses Gerät erkennt die Sprache nicht offline. Mit der Plugin-App „zBoard Voice“ geht es trotzdem, oder du erlaubst in den zBoard-Einstellungen die Online-Erkennung des Systems.",
                "This device can't recognize this language offline. The plugin app “zBoard Voice” can, or you can allow the system's online recognition in the zBoard settings.")
            : L.T("Auf diesem Gerät ist keine Spracherkennung installiert. Die Plugin-App „zBoard Voice“ bringt eine mit.",
                "No speech recognition is installed on this device. The plugin app “zBoard Voice” provides one.");
    }

    void StartSystemVoice(bool offline)
    {
        _recognizer = offline && OperatingSystem.IsAndroidVersionAtLeast(31)
            ? SpeechRecognizer.CreateOnDeviceSpeechRecognizer(this)
            : SpeechRecognizer.CreateSpeechRecognizer(this);
        if (_recognizer == null) return;

        BeginVoice();

        var recognize = new Intent(RecognizerIntent.ActionRecognizeSpeech);
        recognize.PutExtra(RecognizerIntent.ExtraLanguageModel, RecognizerIntent.LanguageModelFreeForm);
        recognize.PutExtra(RecognizerIntent.ExtraLanguage, Layouts.LocaleTag(_language));
        recognize.PutExtra(RecognizerIntent.ExtraPartialResults, true);
        recognize.PutExtra(RecognizerIntent.ExtraPreferOffline, true);

        _recognizer.SetRecognitionListener(new VoiceListener(this));
        _recognizer.StartListening(recognize);
    }

    void BeginVoice()
    {
        if (_composing.Length > 0) CommitComposing(autocorrect: true, separator: string.Empty);
        _voiceActive = true;
        _voiceHasPartial = false;
        _voiceEnded = false;
        string before = TextBeforeCursor(1);
        _voicePrefix = before.Length > 0 && !char.IsWhiteSpace(before[0]) ? " " : string.Empty;
        _suggestionBar?.SetStatus(L.T("Ich höre zu … (antippen zum Beenden)", "Listening … (tap to stop)"));
    }

    // ---------- Plugin (zBoard Voice) ----------

    void StartPluginVoice(PluginInfo plugin)
    {
        string language = _language;
        var recorder = new VoiceRecorder((state, pcm) => OnPluginRecordingFinished(plugin, language, state, pcm));
        if (!recorder.Start(PluginContract.MaxVoiceSeconds))
        {
            Toast.MakeText(this, L.T("Mikrofon nicht verfügbar.", "Microphone not available."), ToastLength.Short)!.Show();
            return;
        }

        _voiceRecorder = recorder;
        _voiceCancel = new CancellationTokenSource();
        BeginVoice();
        _ = PreparePlugin(plugin, language, _voiceGeneration, _voiceCancel.Token);
    }

    /// <summary>Läuft neben der Aufnahme: das Plugin lädt schon sein Modell, oder sagt gleich, dass noch eins fehlt.</summary>
    async Task PreparePlugin(PluginInfo plugin, string language, int generation, CancellationToken cancel)
    {
        _pluginClient ??= new PluginClient(this);
        var status = await _pluginClient.PrepareVoiceAsync(plugin, language, cancel);
        if (generation != _voiceGeneration || status.State == PluginContract.VoiceReady) return;
        if (status.State == null && status.Error == null) return; // keine Antwort: das Erkennen meldet es

        FailPluginVoice(plugin, status.Error);
        if (status.State == PluginContract.VoiceMissing && PackageManager?.GetLaunchIntentForPackage(plugin.Package) is { } setup)
        {
            setup.AddFlags(ActivityFlags.NewTask);
            StartActivity(setup);
        }
    }

    async void OnPluginRecordingFinished(PluginInfo plugin, string language, EndpointState state, byte[] pcm)
    {
        if (!_voiceActive || _voiceCancel == null) return;
        if (state == EndpointState.NoSpeech)
        {
            FailPluginVoice(plugin, L.T("Nichts verstanden.", "Didn't catch that."));
            return;
        }

        _voiceEnded = true;
        _suggestionBar?.SetStatus(L.T("Wird erkannt … (antippen zum Abbrechen)", "Recognizing … (tap to cancel)"));
        int generation = _voiceGeneration;
        _pluginClient ??= new PluginClient(this);
        PluginResult result;
        try
        {
            result = await _pluginClient.RecognizeVoiceAsync(plugin, pcm, VoiceRecorder.SampleRate, language, _voiceCancel.Token);
        }
        catch (Java.Lang.Exception)
        {
            result = new PluginResult(null, null);
        }

        if (generation != _voiceGeneration) return; // abgebrochen
        if (!string.IsNullOrWhiteSpace(result.Text)) OnVoiceFinal(result.Text);
        else FailPluginVoice(plugin, result.Error ?? (result.Text != null ? L.T("Nichts verstanden.", "Didn't catch that.") : null));
    }

    void FailPluginVoice(PluginInfo plugin, string? message)
    {
        Toast.MakeText(this, message ?? L.T($"{plugin.Label} hat nicht geantwortet.", $"{plugin.Label} did not respond."), ToastLength.Long)!.Show();
        EndVoice();
    }

    // ---------- Ende ----------

    void StopVoice(bool cancel)
    {
        if (cancel) _voiceGeneration++; // auch, wenn erst noch geprüft wird, womit erkannt werden soll
        if (_voiceRecorder != null)
        {
            // Zweites Antippen, während das Plugin erkennt: abbrechen
            if (cancel || _voiceEnded) EndVoice();
            else _voiceRecorder.Stop(); // weiter in OnPluginRecordingFinished
            return;
        }

        if (_recognizer == null) return;
        if (cancel)
        {
            _recognizer.Cancel();
            EndVoice();
        }
        else
        {
            _recognizer.StopListening(); // Ergebnis kommt noch über OnResults
            OnVoiceRecordingEnded();
        }
    }

    void OnVoiceRecordingEnded()
    {
        if (!_voiceActive || _voiceEnded) return;
        _voiceEnded = true;
        _suggestionBar?.SetStatus(L.T("Wird erkannt …", "Recognizing …"));
        _voiceHandler ??= new Handler(Looper.MainLooper!);
        _voiceTimeout ??= new Java.Lang.Runnable(() =>
        {
            if (!_voiceActive) return;
            _recognizer?.Cancel();
            EndVoice();
        });
        _voiceHandler.RemoveCallbacks(_voiceTimeout);
        _voiceHandler.PostDelayed(_voiceTimeout, VoiceResultTimeoutMs);
    }

    void EndVoice()
    {
        if (_voiceTimeout != null) _voiceHandler?.RemoveCallbacks(_voiceTimeout);
        var recognizer = _recognizer;
        _recognizer = null;
        _voiceGeneration++;
        _voiceRecorder?.Cancel();
        _voiceRecorder = null;
        _voiceCancel?.Cancel();
        _voiceCancel = null;
        _voiceActive = false;
        _voiceEnded = false;
        // Nicht innerhalb eines Rückrufs des Erkenners zerstören
        if (recognizer != null) (_voiceHandler ??= new Handler(Looper.MainLooper!)).Post(recognizer.Destroy);
        if (_voiceHasPartial)
        {
            Ic?.FinishComposingText();
            _voiceHasPartial = false;
            ArmReader(_voicePartial);
        }

        UpdateSuggestions();
    }

    void OnVoicePartial(string text)
    {
        var ic = Ic;
        if (!_voiceActive || ic == null || string.IsNullOrWhiteSpace(text)) return;
        ic.SetComposingText(J(VoiceText(text)), 1);
        _voiceHasPartial = true;
        _voicePartial = text;
    }

    void OnVoiceFinal(string? text)
    {
        if (!_voiceActive) return; // schon per Zeitlimit beendet
        var ic = Ic;
        if (ic != null && !string.IsNullOrWhiteSpace(text))
        {
            ic.CommitText(J(VoiceText(text)), 1); // ersetzt das Zwischenergebnis
            _voiceHasPartial = false;
            UpdateAutoShift();
            ArmReader(text);
        }

        EndVoice();
    }

    /// <summary>Leerzeichen davor, wenn nötig; Großbuchstabe am Satzanfang.</summary>
    string VoiceText(string text)
    {
        if (_shift != ShiftState.Off && text.Length > 0) text = char.ToUpper(text[0]) + text[1..];
        return _voicePrefix + text;
    }

    void OnVoiceError(SpeechRecognizerError error)
    {
        if (!_voiceActive) return;
        if (_voiceHasPartial)
        {
            // Erkannt wurde schon etwas: behalten statt Fehlermeldung
            EndVoice();
            return;
        }

        // 12 = ERROR_LANGUAGE_NOT_SUPPORTED, 13 = ERROR_LANGUAGE_UNAVAILABLE (Sprachpaket fehlt), beide ab Android 12
        if ((int)error is 12 or 13)
        {
            string tag = Layouts.LocaleTag(_language);
            _voiceInstalled.Remove(tag);
            if (_voicePlugin is { } plugin)
            {
                // Gleich mit dem Plugin weiter; bis zum nächsten Start der Tastatur direkt damit
                _voiceRejected.Add(tag);
                EndVoice();
                StartPluginVoice(plugin);
            }
            else
            {
                Toast.MakeText(this, NoVoiceMessage(), ToastLength.Long)!.Show();
                EndVoice();
            }

            return;
        }

        string message = error switch
        {
            SpeechRecognizerError.NoMatch or SpeechRecognizerError.SpeechTimeout => L.T("Nichts verstanden.", "Didn't catch that."),
            SpeechRecognizerError.Audio => L.T("Mikrofon nicht verfügbar.", "Microphone not available."),
            SpeechRecognizerError.InsufficientPermissions => L.T("Keine Berechtigung für das Mikrofon.", "No permission to use the microphone."),
            SpeechRecognizerError.Network or SpeechRecognizerError.NetworkTimeout => L.T("Spracherkennung braucht eine Verbindung.", "Speech recognition needs a connection."),
            _ => L.T("Spracherkennung fehlgeschlagen.", "Speech recognition failed."),
        };
        Toast.MakeText(this, message, ToastLength.Short)!.Show();
        EndVoice();
    }

    sealed class VoiceListener(ZBoardImeService owner) : Java.Lang.Object, IRecognitionListener
    {
        public void OnReadyForSpeech(Bundle? @params)
        {
        }

        public void OnBeginningOfSpeech()
        {
        }

        public void OnRmsChanged(float rmsdB)
        {
        }

        public void OnBufferReceived(byte[]? buffer)
        {
        }

        public void OnEndOfSpeech() => owner.OnVoiceRecordingEnded();

        public void OnError(SpeechRecognizerError error) => owner.OnVoiceError(error);

        public void OnPartialResults(Bundle? partialResults)
        {
            var text = partialResults?.GetStringArrayList(SpeechRecognizer.ResultsRecognition)?.FirstOrDefault();
            if (text != null) owner.OnVoicePartial(text);
        }

        public void OnResults(Bundle? results) =>
            owner.OnVoiceFinal(results?.GetStringArrayList(SpeechRecognizer.ResultsRecognition)?.FirstOrDefault());

        public void OnEvent(int eventType, Bundle? @params)
        {
        }
    }
}
