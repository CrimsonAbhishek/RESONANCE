using Microsoft.Win32;
public partial class Player
{
    Library library;
    Workspace browser;
    BitmapSource manual;
    static readonly string[] CinemaNames = ["Automatic", "Gallery", "Cinema Fill", "Living Cinema"];
    void CinemaMode(int mode) { p.Cinema = mode; p.Fill = mode != 1; Apply(); }
    static string ImageFile(Track t) => Path.Combine(Preferences.Root, "Covers", (string.IsNullOrWhiteSpace(t.Album) ? t : t with { Title = "" }).Key + ".txt");
    static BitmapSource ReadImage(string path)
    {
        if (path.Length < 3 || !Path.IsPathFullyQualified(path) || path[1] != ':' || new FileInfo(path).Length > 12582912) return null;
        return Media.DecodeImage(File.ReadAllBytes(path), int.MaxValue);
    }
    static BitmapSource LoadOverride(Track t)
    {
        try { return t != null && File.Exists(ImageFile(t)) && new FileInfo(ImageFile(t)).Length < 32768 ? ReadImage(File.ReadAllText(ImageFile(t))) : null; } catch { return null; }
    }
    // Serialize full-source decodes. A later selection invalidates queued work.
    readonly System.Threading.SemaphoreSlim coverReader = new(1);
    int coverRequest;
    bool pendingOverride;
    async Task ReadOverride(Track requested, int serial)
    {
        await coverReader.WaitAsync();
        try
        {
            if (serial != coverRequest || closing) return;
            var bitmap = await Task.Run(() => LoadOverride(requested));
            if (serial != coverRequest || closing || track != requested) return;
            pendingOverride = false;
            if (bitmap != null)
            {
                manual = bitmap; provenance = "Album override"; fromNetwork = false;
                SetArt(bitmap);
            }
            else Discover();
        }
        finally { coverReader.Release(); }
    }
    void ChooseImage()
    {
        var t = track; if (t?.Stream != null) { Notice("Artwork overrides are for local and external tracks"); return; }
        if (t == null) { Notice("Select a track first"); return; }
        var dialog = new OpenFileDialog { Filter = "Album artwork|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dialog.ShowDialog(prefs ?? this) == true) Override(t, dialog.FileName);
    }
    async void Override(Track t, string path)
    {
        if (t == null || t.Stream != null) return;
        try
        {
            var key = ImageFile(t);
            if (path == null) { if (File.Exists(key)) File.Delete(key); }
            else
            {
                var requestId = ++coverRequest;
                await coverReader.WaitAsync();
                BitmapSource chosen;
                try { chosen = await Task.Run(() => ReadImage(path)); } finally { coverReader.Release(); }
                if (closing || requestId != coverRequest) return;
                pendingOverride = false;
                if (chosen == null) throw new InvalidDataException();
                Directory.CreateDirectory(Path.GetDirectoryName(key)); File.WriteAllText(key, path);
                if (track == t) { StopArt(); manual = chosen; provenance = "Album override"; fromNetwork = false; SetArt(chosen); return; }
            }
            if (track == t) { StopArt(); UpdateTrack(); }
        }
        catch { pendingOverride = false; Discover(); Notice("Use a local image up to 12 MiB and 32 megapixels"); }
    }
    void SwitchProvider(bool useLibrary)
    {
        if (p.Library == useLibrary) return;
        ++epoch; discovery.Stop(); StopArt(); library.Stop(); media.Dispose(); media = new();
        p.Library = useLibrary; UpdateTrack(); Save(); _ = Refresh();

    }

    internal bool AnimateWorkspace => !Reduce;
    internal void NativeMode() => SwitchProvider(true);
    internal BitmapSource LibraryCover => p.Library ? activeArt : null;
    internal Button TransportButton(string id, string help, Action action) => Symbol(id, help, action);
    internal FrameworkElement TransportGlyph(string id) => Glyph(id, 19);
    void OpenLibrary()
    {
        if (browser != null) { browser.WindowState = WindowState.Normal; browser.Activate(); return; }
        browser = new Workspace(this, library) { Owner = this };
        browser.Closed += (_, _) => browser = null;
        browser.Show();
    }
}
