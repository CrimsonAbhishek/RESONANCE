global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.IO;
global using System.Threading.Tasks;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Threading;
global using System.Windows.Interop;
global using System.Windows.Input;
global using System.Runtime.InteropServices;
global using Screen = System.Windows.Forms.Screen;
using System.Text.Json;

class Display
{
    public bool Enabled = true;
    public double Brightness = .8;
    public int Mode = -1;
}
class Preferences
{
    public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Resonance");
    public static string FileName => Path.Combine(Root, "preferences-11.json");
    public static string Cache => Path.Combine(Root, "Lyrics");
    public int Schema = 11;
    public int TextMode;
    public bool TranslateSpeech, BrowserAccess, BrowserBridge;
    public string CaptionLanguage = "";
    public bool Centered, OnlineArtwork, ReduceFlash, ManualPalette, AmbientCanvas = true, ShowClock = true;
    public bool Library, MixAudio;
    public int Cinema = 0, Direction;
    public double FocusX=.5, FocusY=.5;
    public int CanvasMode, LyricBackdrop, ClockPosition;
    public double Flow = .84, Colour = 1, Diffusion = .56, Depth = .77, CanvasAudio = .48, Brightness = .83, CoverSize = .94, ClockSize = 1;
    public bool Online, SavePermitted, Split, Fill = true, ShowTrack = true, AmbientLyrics, AmbientLight = true, Reverse, MonoAccent;
    public int Presentation;
    public double Core = 1.35, Bloom = 8, Spread = 24, Trail = .19, Sensitivity = 1, Saturation = 1.08;
    public Dictionary<string, Display> Displays = new();
    public bool Desktop, Light, Reduce = !SystemParameters.ClientAreaAnimation, Parallax, Lyrics, Round = true, Suppress = true, Motion = true;
    public bool Top = true, Bottom = true, Left = true, Right = true;
    public int Mode = 0, Style, Quality = 1, Idle, Shortcut = 0;
    public double Glow = .85, Speed = .9, Offset, Attack = .04, Release = .35, Tint = .65, TextSize = 1;
    public string First = "#ED8559", Second = "#52C4B9", Monitor = "", Device = "", Source = "";
    static JsonSerializerOptions options = new() { IncludeFields = true, WriteIndented = true };
    public Display For(string key) => Displays.TryGetValue(key, out var d) ? d : Displays[key] = new();
    public static Color Parse(string s) => s?.Length == 7 && s.StartsWith("#") && int.TryParse(s.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out var x) ? Color.FromRgb((byte)(x >> 16), (byte)(x >> 8), (byte)x) : throw new FormatException();
    public static Preferences Read(string path)
    {
        if (new FileInfo(path).Length > 65536) throw new FormatException();
        var raw = File.ReadAllText(path);
        using var document = JsonDocument.Parse(raw, new() { MaxDepth = 10 });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Any(x => x.Count() != 1)) throw new FormatException();
        var p = JsonSerializer.Deserialize<Preferences>(raw, options) ?? throw new FormatException();
        if (p.Displays == null || p.Displays.Any(x => x.Value == null || x.Key.Length > 1024 || string.IsNullOrWhiteSpace(x.Key))) throw new FormatException();
        if (!root.TryGetProperty("Schema", out _)) { p.OnlineArtwork = false; p.Schema = 11; }
        if (p.TextMode is < 0 or > 3 || p.CaptionLanguage == null || p.CaptionLanguage.Length > 256 || p.Schema != 11 || p.Direction is < 0 or > 4 || p.FocusX is < 0 or > 1 || p.FocusY is < 0 or > 1 || p.Cinema is < 0 or > 3 || p.CanvasMode is < 0 or > 3 || p.LyricBackdrop is < 0 or > 3 || p.ClockPosition is < 0 or > 2 ||
            p.Flow is < 0 or > 2.5 || p.Colour is < 0 or > 2 || p.Diffusion is < 0 or > 1 || p.Depth is < 0 or > 1 ||
            p.CanvasAudio is < 0 or > 1 || p.Brightness is < .15 or > 1.3 || p.CoverSize is < .5 or > 1 || p.ClockSize is < .55 or > 1.4) throw new FormatException();
        if (document.RootElement.TryGetProperty("Thickness", out _))
        {
            int[] old = [2, 0, 3, 4, 5, 6, 7, 8];
            if (p.Mode is < 0 or > 7) throw new FormatException();
            p.Mode = old[p.Mode];
            foreach (var screen in p.Displays.Values) if (screen.Mode >= 0) screen.Mode = screen.Mode < old.Length ? old[screen.Mode] : throw new FormatException();
            p.Desktop = p.Light && p.Desktop;
            if (p.Desktop) p.Light = false;
        }
        Parse(p.First); Parse(p.Second);
        if (p.Mode is < 0 or > 8 || p.Style is < 0 or > 11 || p.Quality is < 0 or > 2 || p.Shortcut is < 0 or > 2 || p.Idle is < 0 or > 120 || p.Core is < 0 or > 6 || p.Bloom is < 0 or > 40 || p.Spread is < 0 or > 120 || p.Trail is < .02 or > .8 || p.Saturation is < 0 or > 2 || p.Sensitivity is < .1 or > 4 || p.Presentation is < 0 or > 1 || p.Speed is < 0 or > 3 || p.Glow is < 0 or > 1 || p.Offset is < -30 or > 30 || p.Attack is < .005 or > 1 || p.Release is < .01 or > 3 || p.Tint is < 0 or > 1 || p.TextSize is < .7 or > 1.5 || new[] { p.Device, p.Source, p.Monitor }.Any(s => s == null || s.Length > 1000) || p.Displays.Count > 64 || p.Displays.Values.Any(d => d.Mode is < -1 or > 8 || d.Brightness is < 0 or > 1)) throw new FormatException();
        return p;
    }
    public static Preferences Start()
    {
        var legacy = Path.Combine(Root, "preferences.json");
        foreach (var path in new[] { FileName, FileName + ".bak", Path.Combine(Root, "preferences-10.json"), Path.Combine(Root, "preferences-10.json.bak"), legacy }) if (File.Exists(path)) try { return Read(path); } catch { }
        return new();
    }
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp = path + "." + Guid.NewGuid() + ".tmp";
        var serialized = (Preferences)MemberwiseClone();
        serialized.Source = Media.PersistentSource(Source);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(serialized, options);
        if (bytes.Length > 65536) throw new FormatException("Preset is too large");
        try
        {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes); stream.Flush(true);
            }
            if (path == FileName && File.Exists(path))
            {
                bool valid = false;
                try { Read(path); valid = true; } catch (Exception e) { Diagnostic.Event("backup.invalid", e); }
                File.Replace(tmp, path, valid ? path + ".bak" : null);
            }
            else File.Move(tmp, path, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    public static readonly string[] Looks = ["Signature", "Cinema", "Minimal", "Aurora", "Midnight", "Studio", "Dynamic"];
    public void SetLook(int look)
    {
        if (look < 0 || look >= Looks.Length) return;
        // Visual presets never grant permissions, alter output devices or override accessibility.
        (CanvasMode, Presentation, Style, Mode, Light, Flow, Colour, Diffusion, Depth, CanvasAudio, Brightness, CoverSize, Motion) = look switch
        {
            1 => (0, 1, 9, 5, false, .49, .96, .7, .61, .2, .68, 1d, true),
            2 => (1, 0, 9, 2, false, 0d, 0d, 1d, .27, 0d, .48, .81, false),
            3 => (0, 0, 3, 0, true, 1.24, 1.3, .78, .74, .58, 1d, .88, true),
            4 => (3, 0, 4, 5, true, .38, .66, .92, .55, .18, .46, .85, true),
            5 => (2, 0, 0, 2, false, .65, .87, .66, .48, .18, .75, 1d, false),
            6 => (0, 0, 2, 8, true, 1.65, 1.3, .28, .95, .88, .96, .90, true),
            _ => (0, 0, 0, 0, false, .84, 1d, .56, .77, .48, .83, .94, true)
        };
        LyricBackdrop = look switch { 2 => 1, 4 => 3, 5 => 2, _ => 0 }; Split = look == 5; AmbientCanvas = look != 1;
        Fill = true; ManualPalette = false; MonoAccent = false; Parallax = look == 6;
        Glow = look == 4 ? .42 : look == 3 ? .92 : .82; Core = look == 2 ? 1 : 1.35; Bloom = look == 4 ? 5 : 8; Spread = look == 3 ? 49 : 24;
    }
}

static class Diagnostic
{
    static readonly Queue<string> recent = new();
    public static void Event(string code, Exception e = null)
    {
        lock (recent)
        {
            if (recent.Count >= 48) recent.Dequeue();
            recent.Enqueue(DateTime.UtcNow.ToString("HH:mm:ss") + "  " + code + "  " + (e?.GetType().Name ?? ""));
        }
    }
    public static string Report() { lock (recent) return recent.Count == 0 ? "No issues in this session" : string.Join("\n", recent.TakeLast(6)); }
}
