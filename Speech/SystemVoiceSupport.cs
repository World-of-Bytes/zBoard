using Android.Content;
using Android.Speech;

namespace ZBoard.Speech;

/// <summary>Fragt die Offline-Erkennung des Systems, ob sie eine Sprache beherrscht (ab Android 13).</summary>
public static class SystemVoiceSupport
{
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1.5);

    /// <summary>Auf dem Hauptthread aufrufen. Ohne rechtzeitige Antwort: <see cref="OfflineSupport.Unknown"/>.</summary>
    public static async Task<OfflineSupport> CheckAsync(Context context, string languageTag)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33) || !SpeechRecognizer.IsOnDeviceRecognitionAvailable(context))
        {
            return OfflineSupport.Unknown;
        }

        SpeechRecognizer? recognizer = null;
        try
        {
            recognizer = SpeechRecognizer.CreateOnDeviceSpeechRecognizer(context);
            var intent = new Intent(RecognizerIntent.ActionRecognizeSpeech);
            intent.PutExtra(RecognizerIntent.ExtraLanguageModel, RecognizerIntent.LanguageModelFreeForm);
            intent.PutExtra(RecognizerIntent.ExtraLanguage, languageTag);
            var callback = new Callback();
            recognizer.CheckRecognitionSupport(intent, context.MainExecutor!, callback);
            await Task.WhenAny(callback.Result, Task.Delay(Timeout));
            if (!callback.Result.IsCompleted || callback.Result.Result is not { } support) return OfflineSupport.Unknown;
            return VoiceRouting.SupportFor(languageTag, support.InstalledOnDeviceLanguages, support.PendingOnDeviceLanguages,
                support.SupportedOnDeviceLanguages);
        }
        catch (Java.Lang.Exception)
        {
            return OfflineSupport.Unknown;
        }
        finally
        {
            recognizer?.Destroy();
        }
    }

    sealed class Callback : Java.Lang.Object, IRecognitionSupportCallback
    {
        readonly TaskCompletionSource<RecognitionSupport?> _result = new();

        public Task<RecognitionSupport?> Result => _result.Task;

        public void OnSupportResult(RecognitionSupport recognitionSupport) => _result.TrySetResult(recognitionSupport);

        public void OnError(int error) => _result.TrySetResult(null);
    }
}
