using Microsoft.Win32;
public partial class Player
{
    Library library;
    Window browser;
    BitmapSource manual;
    static readonly string[] CinemaNames=["Automatic","Original","Cinema Fill","Living Cinema"];
    void CinemaMode(int mode){p.Cinema=mode;p.Fill=mode!=1;Apply();}
    static string ImageFile(Track t)=>Path.Combine(Preferences.Root,"Covers",(string.IsNullOrWhiteSpace(t.Album)?t:t with{Title=""}).Key+".txt");
    static BitmapSource ReadImage(string path){
        if(path.Length<3||path[1]!=':'||new FileInfo(path).Length>12582912)return null;
        return Media.DecodeImage(File.ReadAllBytes(path),int.MaxValue);
    }
    static BitmapSource LoadOverride(Track t){
        try{return t!=null&&File.Exists(ImageFile(t))?ReadImage(File.ReadAllText(ImageFile(t))):null;}catch{return null;}
    }
    void ChooseImage(){
        var t=track;if(t==null){Notice("Select a track first");return;}
        var dialog=new OpenFileDialog{Filter="Album artwork|*.png;*.jpg;*.jpeg;*.bmp"};
        if(dialog.ShowDialog(prefs??this)==true)Override(t,dialog.FileName);
    }
    void Override(Track t,string path){
        if(t==null)return;
        try{
            var key=ImageFile(t);
            if(path==null){if(File.Exists(key))File.Delete(key);}
            else{
                if(ReadImage(path)==null)throw new InvalidDataException();
                Directory.CreateDirectory(Path.GetDirectoryName(key));File.WriteAllText(key,path);
            }
            if(track==t){StopArt();UpdateTrack();}
        }catch{Notice("Use a local image up to 12 MiB and 32 megapixels");}
    }
    void SwitchProvider(bool useLibrary){
        if(p.Library==useLibrary)return;
        ++epoch;discovery.Stop();StopArt();library.Stop();media.Dispose();media=new();
        p.Library=useLibrary;UpdateTrack();Save();_ = Refresh();
        if(!useLibrary)browser?.Close();
    }
    void OpenLibrary(){
        SwitchProvider(true);
        if(browser!=null){browser.Activate();return;}
        var panel=new DockPanel{Margin=new(24)};
        var win=browser=new Window{Owner=this,Title="RESONANCE Library",Resources=Resources,Width=740,Height=545,MinWidth=540,MinHeight=390,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Ink("#141519"),Foreground=Brushes.White,Content=new Border{Background=Ink("#141519"),Child=panel}};
        void Add(UIElement item,Dock dock=Dock.Top){DockPanel.SetDock(item,dock);panel.Children.Add(item);}
        var heading=Label("Library",28,true);Add(heading);
        var bar=new WrapPanel{Margin=new(0,15,0,12)};Add(bar);
        var search=new TextBox{Height=38,Padding=new(9,6,9,6),Background=Panel,Foreground=Brushes.White,CaretBrush=Brushes.White,ToolTip="Search title, artist or album"};
        NameOf(search,"Search library");Add(search);
        var actions=new WrapPanel{Margin=new(0,14,0,0)};Add(actions,Dock.Bottom);
        var info=Label("",13);info.Foreground=Muted;info.Margin=new(0,12,0,12);Add(info);
        var list=new ListBox{Background=Brushes.Transparent,Foreground=Brushes.White,BorderThickness=new(0),FontSize=16};
        var style=new Style(typeof(ListBoxItem));style.Setters.Add(new Setter(PaddingProperty,new Thickness(10)));list.ItemContainerStyle=style;panel.Children.Add(list);
        bool queue=false,busy=false;
        void Draw(){
            var selected=list.SelectedItem;
            var songs=queue?library.Queue:library.Items;
            list.ItemsSource=songs.Where(x=>x.ToString().Contains(search.Text,StringComparison.CurrentCultureIgnoreCase)).ToList();
            list.SelectedItem=selected;
            heading.Text=queue?"Play queue":"Library";
            info.Text=busy?"Reading tags…":$"{songs.Count} tracks    /    Search title, artist or album    ·    Double-click to play";
        }
        async void Import(bool folder){
            if(busy)return;
            busy=true;Draw();
            try{
                string[] paths;
                if(folder){
                    var d=new OpenFolderDialog();if(d.ShowDialog(win)!=true)return;
                    paths=await Task.Run(()=>Directory.GetFiles(d.FolderName,"*",new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint}));
                }else{
                    var d=new OpenFileDialog{Multiselect=true,Filter="Music|*.mp3;*.wav;*.flac;*.m4a;*.aac|All files|*.*"};if(d.ShowDialog(win)!=true)return;paths=d.FileNames;
                }
                queue=false;int skipped=await library.Import(paths);
                busy=false;Draw();if(skipped>0)info.Text=$"{skipped} unsupported or unreadable files skipped";
            }catch{busy=false;info.Text="Could not read or save the selected music";}
            finally{if(busy){busy=false;Draw();}}
        }
        void PlaySelected(){
            if(list.SelectedItem is not Song song)return;
            if(queue){library.Cursor=list.SelectedIndex<library.Queue.Count && library.Queue[list.SelectedIndex]==song ? list.SelectedIndex : library.Queue.IndexOf(song);library.Stop();library.Command("play",0);}
            else library.Start(song,list.Items.Cast<Song>());
            win.Close();
        }
        Button Tool(WrapPanel row,string name,Action action){var b=TextButton(name,action);b.Height=36;b.Margin=new(0,0,6,4);b.Background=Panel;row.Children.Add(b);return b;}
        Tool(bar,"+ Files",()=>Import(false));Tool(bar,"+ Folder",()=>Import(true));
        Tool(bar,"Library",()=>{queue=false;search.Clear();Draw();});
        Tool(bar,"Queue",()=>{queue=true;search.Clear();Draw();});
        Tool(actions,"Play",PlaySelected);
        Tool(actions,"Add to queue",()=>{if(list.SelectedItem is Song song){library.Queue.Add(song);Draw();info.Text="Queued  ·  "+song.Title;}});
        Button shuffle=null,repeat=null;
        string MixLabel()=>library.Shuffle?"Shuffle on":"Shuffle off";
        string LoopLabel()=>new[]{"Repeat off","Repeat all","Repeat one"}[library.Repeat];
        shuffle=Tool(actions,MixLabel(),()=>{library.Shuffle=!library.Shuffle;library.Mix();shuffle.Content=MixLabel();});
        repeat=Tool(actions,LoopLabel(),()=>{library.Repeat=(library.Repeat+1)%3;repeat.Content=LoopLabel();});
        search.TextChanged+=(_,_)=>Draw();list.MouseDoubleClick+=(_,_)=>PlaySelected();
        list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)PlaySelected();};
        library.Changed+=Draw;win.Closed+=(_,_)=>{library.Changed-=Draw;browser=null;};
        Draw();win.Show();
    }
}
