using Android.Content;
using Android.Media;
using Android.Speech.Tts;

namespace ZBoard.Reader;

/// <summary>Liest Text mit der Sprachausgabe des Systems vor (Stimme und Tempo stellt der Nutzer in Android ein).</summary>
sealed class Speaker : Java.Lang.Object, TextToSpeech.IOnInitListener
{
    readonly TextToSpeech _speech;
    readonly AudioManager? _audio;
    readonly AudioFocusRequestClass _focus;
    (string Text, string Language)? _waiting;   // kam, bevor die Sprachausgabe bereit war
    bool _ready;
    int _utterance;

    public Speaker(Context context)
    {
        var attributes = new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Assistant)!
            .SetContentType(AudioContentType.Speech)!
            .Build()!;
        _audio = (AudioManager?)context.GetSystemService(Context.AudioService);
        _focus = new AudioFocusRequestClass.Builder(AudioFocus.GainTransientMayDuck).SetAudioAttributes(attributes)!.Build()!;
        _speech = new TextToSpeech(context.ApplicationContext, this);
        _speech.SetAudioAttributes(attributes);
        _speech.SetOnUtteranceProgressListener(new Progress(this));
    }

    public void OnInit(OperationResult status)
    {
        _ready = status == OperationResult.Success;
        if (!_ready) Android.Util.Log.Warn("zBoardReader", $"Sprachausgabe nicht verfügbar: {status}");
        if (_ready && _waiting is { } waiting) Speak(waiting.Text, waiting.Language);
        _waiting = null;
    }

    public void Speak(string text, string language)
    {
        if (!_ready)
        {
            _waiting = (text, language);
            return;
        }

        var locale = Java.Util.Locale.ForLanguageTag(language);
        if (_speech.IsLanguageAvailable(locale) >= LanguageAvailableResult.Available) _speech.SetLanguage(locale);
        _audio?.RequestAudioFocus(_focus);
        foreach (string part in SpeechText.Split(text, TextToSpeech.MaxSpeechInputLength))
        {
            _speech.Speak(part, QueueMode.Add, null, (++_utterance).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    public void Stop()
    {
        _waiting = null;
        if (_ready) _speech.Stop();
        _audio?.AbandonAudioFocusRequest(_focus);
    }

    public void Shutdown()
    {
        Stop();
        _speech.Shutdown();
    }

    void Finished(string? utterance)
    {
        if (utterance == _utterance.ToString(System.Globalization.CultureInfo.InvariantCulture)) _audio?.AbandonAudioFocusRequest(_focus);
    }

    sealed class Progress(Speaker owner) : UtteranceProgressListener
    {
        public override void OnStart(string? utteranceId)
        {
        }

        public override void OnDone(string? utteranceId) => owner.Finished(utteranceId);

        [Obsolete("Von Android so vorgegeben")]
        public override void OnError(string? utteranceId) => owner.Finished(utteranceId);
    }
}
