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
    public static string FileName => Path.Combine(Root, "preferences-10.json");
    public static string Cache => Path.Combine(Root, "Lyrics");
    public bool Online, SavePermitted, Split, Fill = true, ShowTrack = true, AmbientLyrics, AmbientLight = true, Reverse, MonoAccent;
    public int Presentation;
    public double Core = 1.6, Bloom = 10, Spread = 30, Trail = .19, Sensitivity = 1, Saturation = 1.08;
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
        var p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path), options) ?? throw new FormatException();
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (document.RootElement.TryGetProperty("Thickness", out _))
        {
            int[] old = [2, 0, 3, 4, 5, 6, 7, 8];
            if (p.Mode is < 0 or > 7) throw new FormatException();
            p.Mode = old[p.Mode];
            foreach (var screen in p.Displays.Values) if (screen.Mode >= 0) screen.Mode = old[screen.Mode];
            p.Desktop = p.Light && p.Desktop;
            if (p.Desktop) p.Light = false;
        }
        Parse(p.First); Parse(p.Second);
        if (p.Mode is < 0 or > 8 || p.Style is < 0 or > 9 || p.Quality is < 0 or > 2 || p.Shortcut is < 0 or > 2 || p.Idle is < 0 or > 120 || p.Core is < 0 or > 6 || p.Bloom is < 0 or > 40 || p.Spread is < 0 or > 120 || p.Trail is < .02 or > .8 || p.Saturation is < 0 or > 2 || p.Sensitivity is < .1 or > 4 || p.Presentation is < 0 or > 1 || p.Speed is < 0 or > 3 || p.Glow is < 0 or > 1 || p.Offset is < -30 or > 30 || p.Attack is < .005 or > 1 || p.Release is < .01 or > 3 || p.Tint is < 0 or > 1 || p.TextSize is < .7 or > 1.5 || new[] { p.Device, p.Source, p.Monitor }.Any(s => s == null || s.Length > 1000) || p.Displays.Count > 64 || p.Displays.Values.Any(d => d.Mode is < -1 or > 8 || d.Brightness is < 0 or > 1)) throw new FormatException();
        return p;
    }
    public static Preferences Start()
    {
        var legacy = Path.Combine(Root, "preferences.json");
        foreach (var path in new[] { FileName, FileName + ".bak", legacy }) if (File.Exists(path)) try { return Read(path); } catch { }
        return new();
    }
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp = path + "." + Guid.NewGuid() + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, options)); if (path == FileName && File.Exists(path))
        {
            try { Read(path); File.Copy(path, path + ".bak", true); } catch { }
        }
        File.Move(tmp, path, true);
    }
}
