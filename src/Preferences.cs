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
    public static string FileName => Path.Combine(Root, "preferences.json");
    public static string Cache => Path.Combine(Root, "Lyrics");
    public Dictionary<string, Display> Displays = new();
    public bool Desktop, Light, Reduce = !SystemParameters.ClientAreaAnimation, Parallax, Lyrics, Round = true, Suppress = true, Motion = true;
    public bool Top = true, Bottom = true, Left = true, Right = true;
    public int Mode = 1, Style, Quality = 1, Idle, Shortcut = 0;
    public double Glow = .65, Thickness = 95, Speed = .65, Offset, Attack = .04, Release = .35, Tint = .65, TextSize = 1;
    public string First = "#ED8559", Second = "#52C4B9", Monitor = "", Device = "", Source = "", Contact = "";
    static JsonSerializerOptions options = new() { IncludeFields = true, WriteIndented = true };
    public Display For(string key) => Displays.TryGetValue(key, out var d) ? d : Displays[key] = new();
    public static Color Parse(string s) => s?.Length == 7 && s.StartsWith("#") && int.TryParse(s.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out var x) ? Color.FromRgb((byte)(x >> 16), (byte)(x >> 8), (byte)x) : throw new FormatException();
    public static Preferences Read(string path)
    {
        if (new FileInfo(path).Length > 65536) throw new FormatException();
        var p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path), options) ?? throw new FormatException();
        Parse(p.First); Parse(p.Second);
        if (p.Mode is < 0 or > 7 || p.Style is < 0 or > 9 || p.Quality is < 0 or > 2 || p.Shortcut is < 0 or > 2 || p.Idle is < 0 or > 120 || p.Thickness is < 10 or > 300 || p.Speed is < 0 or > 3 || p.Glow is < 0 or > 1 || p.Offset is < -30 or > 30 || p.Attack is < .005 or > 1 || p.Release is < .01 or > 3 || p.Tint is < 0 or > 1 || p.TextSize is < .7 or > 1.5 || new[] { p.Device, p.Source, p.Contact, p.Monitor }.Any(s => s == null || s.Length > 1000) || p.Displays.Count > 64 || p.Displays.Values.Any(d => d.Mode is < -1 or > 7 || d.Brightness is < 0 or > 1)) throw new FormatException();
        return p;
    }
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp = path + "." + Guid.NewGuid() + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, options)); File.Move(tmp, path, true);
    }
}
