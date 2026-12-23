using System.Security.Cryptography;
using Android.App;
using Android.Content;
using ZBoard.Plugins;

namespace ZBoard.Voice;

public enum ModelState
{
    Missing,
    Downloading,

    /// <summary>Heruntergeladen, wird geprüft und an seinen Platz kopiert.</summary>
    Checking,
    Ready,
}

/// <param name="Progress">Beim Laden 0–1, sonst 0.</param>
public sealed record ModelStatus(ModelState State, double Progress = 0);

/// <summary>
/// Die Sprachmodelle auf dem Gerät. Heruntergeladen wird mit dem Download-Dienst von Android: Er lädt weiter, wenn die
/// App in den Hintergrund geht, und setzt nach Verbindungsabbrüchen fort. Danach wird die Datei geprüft und in den
/// geschützten Speicher der App verschoben; erst dort wird sie benutzt.
/// </summary>
public sealed class ModelStore(Context context)
{
    static readonly Lock Gate = new();
    static readonly HashSet<string> Checking = [];
    static readonly HashSet<string> Damaged = [];

    readonly Context _context = context.ApplicationContext!;

    ISharedPreferences Prefs => _context.GetSharedPreferences("voice", FileCreationMode.Private)!;

    DownloadManager Downloads => (DownloadManager)_context.GetSystemService(Context.DownloadService)!;

    public string PathOf(VoiceModel model) => Path.Combine(_context.FilesDir!.AbsolutePath, "models", model.File);

    string? DownloadPath(VoiceModel model) =>
        _context.GetExternalFilesDir(null) is { } directory ? Path.Combine(directory.AbsolutePath, model.File) : null;

    public bool IsReady(VoiceModel model) => File.Exists(PathOf(model));

    /// <summary>Das gewählte Modell, sonst das erste vorhandene; null, wenn noch keins da ist.</summary>
    public VoiceModel? Active
    {
        get
        {
            string? chosen = Prefs.GetString("model", null);
            return VoiceModels.All.Where(IsReady).OrderBy(m => m.Id == chosen ? 0 : 1).FirstOrDefault();
        }
    }

    public void Choose(VoiceModel model) => Prefs.Edit()!.PutString("model", model.Id)!.Apply();

    /// <summary>Stand des Modells; stößt nach dem Herunterladen das Prüfen an.</summary>
    public ModelStatus StatusOf(VoiceModel model)
    {
        if (IsReady(model)) return new ModelStatus(ModelState.Ready);
        lock (Gate)
        {
            if (Checking.Contains(model.Id)) return new ModelStatus(ModelState.Checking);
        }

        long id = Prefs.GetLong(DownloadKey(model), -1);
        if (id < 0) return new ModelStatus(ModelState.Missing);

        using var query = new DownloadManager.Query();
        query.SetFilterById(id);
        using var row = Downloads.InvokeQuery(query);
        if (row == null || !row.MoveToFirst())
        {
            Forget(model); // in der Download-Liste des Systems gelöscht
            return new ModelStatus(ModelState.Missing);
        }

        var status = (DownloadStatus)row.GetInt(row.GetColumnIndexOrThrow(DownloadManager.ColumnStatus));
        switch (status)
        {
            case DownloadStatus.Successful:
                lock (Gate)
                {
                    if (!Checking.Add(model.Id)) return new ModelStatus(ModelState.Checking);
                }

                _ = Task.Run(() => Install(model, id));
                return new ModelStatus(ModelState.Checking);
            case DownloadStatus.Failed:
                MarkDamaged(model);
                Downloads.Remove(id);
                Forget(model);
                return new ModelStatus(ModelState.Missing);
            default:
                long done = row.GetLong(row.GetColumnIndexOrThrow(DownloadManager.ColumnBytesDownloadedSoFar));
                return new ModelStatus(ModelState.Downloading, Math.Clamp(done / (double)model.Bytes, 0, 1));
        }
    }

    /// <summary>Ob der letzte Versuch gescheitert ist (einmalig abfragbar, für die Meldung in der App).</summary>
    public static bool TakeFailure(VoiceModel model)
    {
        lock (Gate) return Damaged.Remove(model.Id);
    }

    static void MarkDamaged(VoiceModel model)
    {
        lock (Gate) Damaged.Add(model.Id);
    }

    public bool HasSpaceFor(VoiceModel model) =>
        // Beim Verschieben liegt das Modell kurz zweimal auf dem Gerät
        _context.FilesDir!.UsableSpace > model.Bytes * 2 + 50_000_000;

    public void StartDownload(VoiceModel model, bool allowMetered)
    {
        if (StatusOf(model).State != ModelState.Missing) return;
        if (DownloadPath(model) is not { } target) throw new IOException("Kein Speicher für den Download");
        File.Delete(target); // Rest eines früheren Versuchs; sonst weicht Android auf einen anderen Namen aus

        using var request = new DownloadManager.Request(Android.Net.Uri.Parse(model.Url)!);
        request.SetTitle($"zBoard Voice: {model.Name}");
        request.SetAllowedOverMetered(allowMetered);
        request.SetAllowedOverRoaming(false);
        request.SetDestinationInExternalFilesDir(_context, null, model.File);
        long id = Downloads.Enqueue(request);
        Prefs.Edit()!.PutLong(DownloadKey(model), id)!.Apply();
    }

    /// <summary>Bricht einen Download ab oder löscht das Modell.</summary>
    public void Delete(VoiceModel model)
    {
        long id = Prefs.GetLong(DownloadKey(model), -1);
        if (id >= 0) Downloads.Remove(id);
        Forget(model);
        File.Delete(PathOf(model));
    }

    void Install(VoiceModel model, long id)
    {
        try
        {
            string source = DownloadPath(model) ?? throw new IOException("Kein Zugriff auf den Download");
            if (!IsIntact(model, source)) throw new InvalidDataException("Modell unvollständig oder beschädigt");
            string target = PathOf(model);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target + ".part", overwrite: true); // anderer Speicherbereich: erst vollständig kopieren
            File.Move(target + ".part", target, overwrite: true);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Android.Util.Log.Warn("zBoardVoice", $"Modell {model.Id} nicht übernommen: {e.Message}");
            MarkDamaged(model);
        }
        finally
        {
            Downloads.Remove(id); // löscht auch die heruntergeladene Datei
            Forget(model);
            lock (Gate) Checking.Remove(model.Id);
        }
    }

    static bool IsIntact(VoiceModel model, string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length < model.MinBytes) return false;
        Span<byte> start = stackalloc byte[4];
        file.ReadExactly(start);
        if (!VoiceModels.HasModelHeader(start)) return false;
        if (model.Sha1 == null) return true;
        file.Position = 0;
        return Convert.ToHexString(SHA1.HashData(file)).Equals(model.Sha1, StringComparison.OrdinalIgnoreCase);
    }

    void Forget(VoiceModel model) => Prefs.Edit()!.Remove(DownloadKey(model))!.Apply();

    static string DownloadKey(VoiceModel model) => "download." + model.Id;

    /// <summary>Zustand für zBoard (<see cref="PluginContract.KeyVoiceState"/>).</summary>
    public string VoiceState()
    {
        if (Active != null) return PluginContract.VoiceReady;
        return VoiceModels.All.Any(m => StatusOf(m).State is ModelState.Downloading or ModelState.Checking)
            ? PluginContract.VoiceLoading
            : PluginContract.VoiceMissing;
    }

    /// <summary>Kopiert das kleine VAD-Modell aus der App ins Dateisystem (whisper.cpp braucht einen Pfad).</summary>
    public string VadPath()
    {
        string path = Path.Combine(_context.FilesDir!.AbsolutePath, "silero-vad.bin");
        lock (Gate)
        {
            if (File.Exists(path)) return path;
            using (var asset = _context.Assets!.Open("silero-vad.bin"))
            using (var file = File.Create(path + ".part"))
            {
                asset.CopyTo(file);
            }

            File.Move(path + ".part", path, overwrite: true);
            return path;
        }
    }
}
