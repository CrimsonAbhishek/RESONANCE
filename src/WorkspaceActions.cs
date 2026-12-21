using System.Threading;
using Microsoft.Win32;
using System.Windows.Controls.Primitives;
using System.Diagnostics;
public partial class Workspace
{
    void LoadImage(object sender, RoutedEventArgs e) => Paint((Image)sender);
    void ImageChanged(object sender, DependencyPropertyChangedEventArgs e) { if (((Image)sender).IsLoaded) Paint((Image)sender); }
    async void Paint(Image img)
    {
        var data = img.DataContext;
        img.Source = null;
        var song = data is Row row ? row.Song : (data as Tile)?.Song;
        if (song == null) return;
        if (cache.TryGetValue(song.Id, out var previous)) { img.Source = previous; return; }
        var token = request?.Token ?? default;
        await thumbnails.WaitAsync();
        try
        {
            if (!img.IsLoaded || img.DataContext != data) return;
            BitmapSource bitmap;
            if (song.Remote != null)
            {
                if (!consent || token.IsCancellationRequested) return;
                bitmap = await Audius.Image(song.Remote, token);
            }
            else
            {
                bitmap = await Task.Run(() => Tags.Read(song.Path, default, 280).Image);
                if (cache.Count >= 72) cache.Remove(cache.Keys.First());
                cache[song.Id] = bitmap;
            }
            if (img.DataContext == data) img.Source = bitmap;
        }
        catch { }
        finally { thumbnails.Release(); }
    }
    void Ask(string title, string details, Action yes)
    {
        if (Player.ConfirmWith(this, title, details, "Continue")) yes();
    }
    void NamePlaylist(string old)
    {
        var box = new TextBox { Text = old ?? "", MaxLength = 90, Padding = new(10), Margin = new(0, 18, 0, 12) };
        var panel = new StackPanel { Margin = new(22) };
        var win = new Window { Owner = this, Title = "Playlist", WindowStyle = WindowStyle.None, Background = Ink("#1D2023"), Foreground = Brushes.White, Width = 380, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = panel };
        win.Resources.MergedDictionaries.Add(player.Resources);
        var caption = Player.Label(old == null ? "New playlist" : "Rename playlist", 18, true);
        panel.Children.Add(caption); panel.Children.Add(box);
        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(actions);
        Add(actions, "Save", () =>
        {
            if (!db.Playlist(old, box.Text)) { caption.Text = "Choose a unique name"; return; }
            win.DialogResult = true; Go("Playlists");
        }, true).IsDefault = true;
        Add(actions, "Cancel", win.Close).IsCancel = true;
        win.Loaded += (_, _) => { box.Focus(); box.SelectAll(); }; win.ShowDialog();
    }
    void Star(object sender, RoutedEventArgs e)
    {
        var row = (Row)((Button)sender).DataContext;
        if (!db.Data.Stars.Add(row.Song.Id)) db.Data.Stars.Remove(row.Song.Id); db.Edit();
    }
    void PopupMenu(FrameworkElement target, List<(string label, Action action)> choices)
    {
        var panel = new StackPanel { MinWidth = 205, MaxWidth = 360 };
        var border = new Border
        {
            Padding = new(6),
            CornerRadius = new(12),
            Background = Ink("#25282B"),
            BorderThickness = new(1),
            BorderBrush = Ink("#45494B"),
            Child = new ScrollViewer { MaxHeight = 380, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel }
        };
        border.Resources.MergedDictionaries.Add(player.Resources);
        var popup = new Popup { Child = border, StaysOpen = false, AllowsTransparency = true, PlacementTarget = target, Placement = PlacementMode.Bottom };
        foreach (var option in choices)
        {
            var button = Add(panel, option.label, () => { popup.IsOpen = false; option.action(); });
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
        }
        popup.IsOpen = true;
    }
    void More(object sender, RoutedEventArgs e)
    {
        var b = (Button)sender; var row = (Row)b.DataContext; var song = row.Song;
        List<(string, Action)> choices = [("Play", () => Play(row)), ("Play next", () => db.Enqueue(song, true)), ("Add to queue", () => db.Enqueue(song, false))];
        if (page == "Queue" && Find.Text.Trim() == "")
        {
            choices.Add(("Move up", () => db.Move(row.Position, -1))); choices.Add(("Move down", () => db.Move(row.Position, 1)));
            choices.Add(("Remove from queue", () => db.Move(row.Position, 0)));
        }
        if (song.Remote is Listing track)
        {
            choices.Add(("More from @" + track.Handle, () => { Go("Discover"); Search(track.ArtistId); }));
            choices.Add(("Open on Audius", () => Link(track.Link)));
        }
        else
        {
            if (playlist != "")
            {
                var items = db.Data.Lists[playlist]; int i = items.IndexOf(song.Id);
                void MoveTo(int j) { items.RemoveAt(i); items.Insert(j, song.Id); db.Edit(); }
                if (i > 0) choices.Add(("Earlier in playlist", () => MoveTo(i - 1)));
                if (i >= 0 && i < items.Count - 1) choices.Add(("Later in playlist", () => MoveTo(i + 1)));
            }
            if (playlist != "") choices.Add(("Remove from playlist", () => { db.Data.Lists[playlist].Remove(song.Id); db.Edit(); }));
            foreach (var pair in db.Data.Lists) if (!pair.Value.Contains(song.Id)) choices.Add(("Add to " + pair.Key, () => { pair.Value.Add(song.Id); db.Edit(); }));
            choices.Add(("New playlist…", () =>
            {
                var known = db.Data.Lists.Keys.ToHashSet(); var before = known.Count; NamePlaylist(null); if (db.Data.Lists.Count > before)
                {
                    var key = db.Data.Lists.Keys.FirstOrDefault(x => !known.Contains(x)); if (key != null) { db.Data.Lists[key].Add(song.Id); db.Edit(); }
                }
            }
            ));
            choices.Add(("Remove from library", () => Ask("Remove this track?", "Your audio file will stay on disk. This also removes it from playlists and the queue.", () => db.Forget(song))));
        }
        PopupMenu(b, choices);
    }
    async void Import(bool folder, string path = null)
    {
        if (scan != null) return;
        IEnumerable<string> paths;
        if (folder)
        {
            if (path == null) { var picker = new OpenFolderDialog(); if (picker.ShowDialog(this) != true) return; path = picker.FolderName; }
            paths = Library.Files(path);
        }
        else
        {
            var picker = new OpenFileDialog { Multiselect = true, Filter = "Music|*.mp3;*.wav;*.flac;*.m4a;*.aac" };
            if (picker.ShowDialog(this) != true) return;
            paths = picker.FileNames;
        }
        var operation = scan = new(); Draw(); Message.Text = "Reading music tags…";
        try
        {
            var progress = new Progress<int>(n => { if (scan == operation) Message.Text = $"Checked {n:N0} files…"; });
            int skipped = await db.Import(paths, scan.Token, progress);
            if (folder && !db.Data.Folders.Contains(path, StringComparer.OrdinalIgnoreCase)) { db.Data.Folders.Add(path); db.Edit(false); }
            cache.Clear(); Go("Songs"); Message.Text = $"{db.Items.Count:N0} tracks in library · {skipped} unreadable or unsupported";
        }
        catch (OperationCanceledException) { Message.Text = "Import cancelled."; }
        catch { Message.Text = "Unable to read this selection. Check file access."; }
        finally { operation.Dispose(); scan = null; Draw(); }
    }
    void FolderMenu(string path)
    {
        PopupMenu(Heading, [("Rescan folder",()=>Import(true,path)),("Relocate missing files",async()=>{
            var picker=new OpenFolderDialog();if(picker.ShowDialog(this)!=true)return;
            try{var count=await db.Relocate(path,picker.FolderName);Message.Text=$"{count} tracks reconnected.";Draw();}
            catch{Message.Text="Could not reconnect this folder.";}
        }),("Forget folder reference",()=>{db.Data.Folders.Remove(path);db.Edit();})]);
    }
    void ImportPlaylist()
    {
        var picker = new OpenFileDialog { Filter = "UTF-8 playlist|*.m3u;*.m3u8" };
        if (picker.ShowDialog(this) != true) return;
        try
        {
            var file = picker.FileName;
            if (new FileInfo(file).Length > 2097152) throw new InvalidDataException();
            var paths = db.Items.ToDictionary(s => s.Path, s => s.Id, StringComparer.OrdinalIgnoreCase);
            var ids = new List<Guid>();
            foreach (var line in File.ReadLines(file, new System.Text.UTF8Encoding(false, true)).Take(50000))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#') || line.Contains("://") || line.StartsWith(@"\\")) continue;
                string path = Path.GetFullPath(line, Path.GetDirectoryName(file));
                if (paths.TryGetValue(path, out var id)) ids.Add(id);
            }
            if (ids.Count == 0) { Message.Text = "Import the local music files before importing their playlist."; return; }
            var name = Path.GetFileNameWithoutExtension(file).Trim();
            if (!db.Playlist(null, name)) { Message.Text = "Choose a playlist with a unique filename."; return; }
            db.Data.Lists[name] = ids.Distinct().ToList(); db.Edit();
        }
        catch { Message.Text = "Use a local UTF-8 playlist under 2 MiB."; }
    }
    void ExportPlaylist()
    {
        var picker = new SaveFileDialog { Filter = "UTF-8 playlist|*.m3u8", DefaultExt = ".m3u8", OverwritePrompt = true };
        if (picker.ShowDialog(this) != true || !picker.FileName.EndsWith(".m3u8", StringComparison.OrdinalIgnoreCase)) return;
        try { File.WriteAllLines(picker.FileName, db.Data.Lists[playlist].Where(db.ById.ContainsKey).Select(id => db.ById[id].Path)); }
        catch { Message.Text = "Cannot save the playlist here."; }
    }
    void Link(string url)
    {
        try
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.Host == "audius.co")
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch { Message.Text = "Cannot open this link."; }
    }
    async void Search(string artist = null)
    {
        if (!consent)
        {
            consent = Player.ConfirmWith(this, "Connect to Audius?", "By continuing you agree to the linked Audius API terms and privacy policy. Search text and track requests go to Audius. Its network nodes receive artwork and audio requests. No downloads. Access is limited to this library window and tracks you queue.", "Connect");
            if (!consent) return;
        }
        request?.Cancel(); request?.Dispose(); var job = request = new(); var token = job.Token;
        online.Clear(); Draw(); Message.Text = "Searching Audius…";
        try
        {
            var records = await Audius.Instance.Browse(Find.Text, artist, token);
            if (token.IsCancellationRequested) return;
            online = records.Select(x => x.Song()).ToList(); Draw(); ScrollTop();
            Message.Text = online.Count > 0 ? "Streamable tracks only   ·   Open the track menu for the artist and original page." : "No eligible public tracks found.";
        }
        catch (Exception ex) { if (!token.IsCancellationRequested) Message.Text = ex is InvalidDataException ? ex.Message : "Audius unavailable. Check your connection and retry."; }
    }
}
