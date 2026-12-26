using Android.AccessibilityServices;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Views.Accessibility;

namespace ZBoard.Reader;

/// <summary>
/// Bedienungshilfe, die nach einem Diktat die nächste Antwort vorliest. Ohne Auftrag von zBoard bekommt sie keine
/// Ereignisse anderer Apps. Mit Auftrag schaut sie nur in die App, in die diktiert wurde, und nur, bis die Antwort
/// vorgelesen ist (höchstens zweimal zehn Minuten). Gelesenes bleibt im Arbeitsspeicher; Internet hat die App nicht.
/// </summary>
[Service(
    Name = "de.World_of_Bytes.zBoard.Reader.ReaderService",
    Label = "zBoard Reader",
    Permission = Android.Manifest.Permission.BindAccessibilityService,
    Exported = true)]
[IntentFilter(new[] { "android.accessibilityservice.AccessibilityService" })]
[MetaData("android.accessibilityservice", Resource = "@xml/reader_service")]
public sealed class ReaderService : AccessibilityService
{
    const int TickMs = 500;

    /// <summary>Auch ohne Ereignis ab und zu nachsehen: Manche Apps melden Änderungen nicht.</summary>
    const int TicksPerRead = 4;

    /// <summary>Läuft die Bedienungshilfe, ist sie hier; sonst <c>null</c> (gleicher Prozess wie der Plugin-Dienst).</summary>
    public static ReaderService? Instance { get; private set; }

    Handler? _handler;
    Java.Lang.Runnable? _tick;
    Speaker? _speaker;
    ReplyTracker? _tracker;
    ScreenSnapshot? _screen;
    string _package = string.Empty;
    string _language = "en";
    bool _dirty;
    int _ticks;

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();
        _handler = new Handler(Looper.MainLooper!);
        _tick = new Java.Lang.Runnable(Tick);
        Instance = this;
        Watch(null);
    }

    /// <summary>zBoard hat in <paramref name="package"/> Text diktiert: auf die Antwort warten.</summary>
    public void Arm(string package, string text, string language)
    {
        Stop();
        _speaker ??= new Speaker(this); // startet die Sprachausgabe schon, damit sie nachher bereit ist
        _package = package;
        _language = language;
        _tracker = new ReplyTracker(text, SystemClock.ElapsedRealtime());
        _screen = null;
        _dirty = true;
        _ticks = 0;
        Watch(package);
        Tick();
    }

    /// <summary>Nicht mehr mitlesen und sofort still sein.</summary>
    public void Stop()
    {
        _speaker?.Stop();
        Finish();
    }

    void Finish()
    {
        if (_tick != null) _handler?.RemoveCallbacks(_tick);
        if (_tracker == null) return;
        _tracker = null;
        _screen = null;
        Watch(null);
    }

    /// <summary>Ereignisse nur aus dieser App; <c>null</c>: aus keiner fremden.</summary>
    void Watch(string? package)
    {
        var info = ServiceInfo;
        if (info == null) return;
        info.PackageNames = [package ?? PackageName!];
        SetServiceInfo(info);
    }

    void Tick()
    {
        if (_tracker == null) return;
        if (_dirty || _ticks++ % TicksPerRead == 0)
        {
            _dirty = false;
            var root = RootInActiveWindow;
            _screen = root?.PackageName == _package ? ScreenReader.Read(root) : null;
        }

        string? text = _tracker.Update(_screen, SystemClock.ElapsedRealtime());
        if (text != null)
        {
#if DEBUG
            Android.Util.Log.Info("zBoardReaderTest", "SPEAK " + text.Replace('\n', '|')); // nur Testversion, für tools/emulator_test.py
#endif
            _speaker?.Speak(text, _language);
        }

        if (_tracker.Phase == ReplyPhase.Done) Finish();
        else _handler?.PostDelayed(_tick!, TickMs);
    }

    public override void OnAccessibilityEvent(AccessibilityEvent? e) => _dirty = true;

    public override void OnInterrupt() => Stop();

    public override bool OnUnbind(Intent? intent)
    {
        Close();
        return base.OnUnbind(intent);
    }

    public override void OnDestroy()
    {
        Close();
        base.OnDestroy();
    }

    void Close()
    {
        if (Instance == this) Instance = null;
        if (_tick != null) _handler?.RemoveCallbacks(_tick);
        _tracker = null;
        _speaker?.Shutdown();
        _speaker = null;
    }
}
