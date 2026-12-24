using Microsoft.Win32;
using System.Text;

public partial class Player
{
    Window studio;
    TextBox script;
    Button useStudio;
    void OpenStudio()
    {
        if(studio!=null){studio.Activate();return;}
        var song=library.CurrentSong;
        var target=track;
        bool Active()=>p.Library && song!=null && library.CurrentSong?.Id==song.Id && song.Remote==null &&
            target!=null && target.Stream==null && track?.Key==target.Key && library.Duration>0;
        if(!Active()){
            ConfirmWith(prefs??this,"Select a local track","Play or pause a file from your library to edit its lyrics. Studio uses the native playback clock.","OK");
            return;
        }
        var window=studio=new Window{Owner=prefs??this,Title="RESONANCE    /    Lyric Studio",Resources=Resources,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Ink("#14151A"),Foreground=Brushes.White,
            Width=Math.Min(1060,SystemParameters.WorkArea.Width),Height=Math.Min(632,SystemParameters.WorkArea.Height),
            MinWidth=725,MinHeight=456,FontFamily=FontFamily,WindowStyle=WindowStyle.None};
        var rootPanel=new DockPanel{Margin=new(26,21,26,22)};
        window.Content=new Border{Background=window.Background,Child=rootPanel};
        void Docked(UIElement element,Dock side){DockPanel.SetDock(element,side);rootPanel.Children.Add(element);}
        var header=new DockPanel();
        Docked(header,Dock.Top);
        header.Background=Brushes.Transparent;
        header.MouseLeftButtonDown+=(_,a)=>{if(!a.Handled)window.DragMove();};
        var close=TextButton("Close",window.Close);
        DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
        var head=Label("Lyric Studio",28,true);DockPanel.SetDock(head,Dock.Left);header.Children.Add(head);
        var titleText=Label(song.Title,16);titleText.Margin=new(22,0,10,0);titleText.Foreground=Muted;header.Children.Add(titleText);
        var tools=new WrapPanel{Margin=new(0,14,0,15)};
        Docked(tools,Dock.Top);
        var notice=Label("Use only text you own or have permission to edit.   •   UTF-8 LRC",13);notice.Foreground=Muted;
        Docked(notice,Dock.Bottom);
        var bar=new DockPanel{Margin=new(0,16,0,14)};Docked(bar,Dock.Bottom);
        var body=new Grid();rootPanel.Children.Add(body);
        body.ColumnDefinitions.Add(new(){Width=new GridLength(1.15,GridUnitType.Star)});
        body.ColumnDefinitions.Add(new());
        var editor=script=new TextBox{AcceptsReturn=true,AcceptsTab=false,TextWrapping=TextWrapping.Wrap,UndoLimit=80,
            Background=Ink("#202127"),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderThickness=new(0),
            VerticalAlignment=VerticalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Top,Height=double.NaN,
            Padding=new(15),FontFamily=new("Cascadia Mono, Consolas"),FontSize=16,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxLength=262144};
        System.Windows.Automation.AutomationProperties.SetName(editor,"Editable lyric lines");
        body.Children.Add(editor);
        var preview=new VerseView{Margin=new(22)};preview.SetTempo(target.Tempo);
        var emptyPreview=Label("Add lines, then stamp each cue",16);emptyPreview.HorizontalAlignment=HorizontalAlignment.Center;
        var stage=new Grid{Background=new LinearGradientBrush(Ink("#303037").Color,Ink("#191A20").Color,64)};
        Grid.SetColumn(stage,1);body.Children.Add(stage);stage.Children.Add(preview);stage.Children.Add(emptyPreview);
        string saved="";
        bool pending=false;
        long changed=0;
        editor.TextChanged+=(_,_)=>{pending=true;changed=Environment.TickCount64;};
        void Edit(int start,int count,string value,int caret)
        {
            editor.BeginChange();
            try{
                editor.Select(start,count);editor.SelectedText=value;
                editor.CaretIndex=Math.Clamp(caret,0,editor.Text.Length);
            }finally{editor.EndChange();}
            editor.Focus();editor.ScrollToLine(editor.GetLineIndexFromCharacterIndex(editor.CaretIndex));
        }
        void Nudge(double amount,bool all=false,bool stamp=false)
        {
            if(stamp&&!Active())return;
            string raw=editor.Text;
            if(all){Edit(0,raw.Length,Lyrics.Shift(raw,amount),editor.CaretIndex);return;}
            int caret=editor.CaretIndex;
            int start=caret==0?0:raw.LastIndexOf('\n',caret-1)+1;
            int end=raw.IndexOf('\n',caret);
            if(end<0)end=raw.Length;
            string line=raw[start..end].TrimEnd('\r');
            string value=stamp?Lyrics.Anchor(raw,line,library.Position):Lyrics.Shift(line,amount);
            Edit(start,line.Length,value,stamp?end+1+value.Length-line.Length:start);
        }
        Button Tool(string label,Action action)
        {
            var b=TextButton(label,action);b.Margin=new(0,2,5,2);tools.Children.Add(b);return b;
        }
        Tool("Import…",()=>{
            var dlg=new OpenFileDialog{Filter="Local lyrics|*.lrc;*.txt"};
            if(dlg.ShowDialog(window)!=true)return;
            try{
                if(new FileInfo(dlg.FileName).Length>262144)throw new FormatException();
                string raw=File.ReadAllText(dlg.FileName,new UTF8Encoding(false,true));
                Lyrics.Parse(raw);
                Edit(0,editor.Text.Length,raw,0);saved=editor.Text;
                notice.Text="Loaded a copy. Your original stays in place.";
            }catch{notice.Text="Choose a UTF-8 lyric file up to 256 KiB.";}
        });
        var stampButton=Tool("Stamp cue   F8",()=>Nudge(0,stamp:true));stampButton.Background=Brushes.AntiqueWhite;stampButton.Foreground=Panel;
        Tool("−100 ms",()=>Nudge(-.1));Tool("+100 ms",()=>Nudge(.1));
        Tool("All −250",()=>Nudge(-.25,true));Tool("All +250",()=>Nudge(.25,true));
        Tool("Undo",()=>editor.Undo());Tool("Redo",()=>editor.Redo());
        var attach=useStudio=Tool("Use on track",()=>{
            if(!Active())return;
            try{
                Lyrics.StoreImport(target,editor.Text,library.Duration);saved=editor.Text;
                Discover(true);notice.Text="Saved a private copy for this track. The source file is unchanged.";
            }catch{notice.Text="Could not save. Check cue text and file access.";}
        });
        Tool("Export LRC…",()=>{
            var save=new SaveFileDialog{Filter="LRC|*.lrc",FileName="Studio edit.lrc",OverwritePrompt=true};
            if(save.ShowDialog(window)!=true)return;
            try{
                if(!System.IO.Path.GetExtension(save.FileName).Equals(".lrc",StringComparison.OrdinalIgnoreCase)
                   || Lyrics.Parse(editor.Text).Length==0)throw new FormatException();
                File.WriteAllText(save.FileName,editor.Text,new UTF8Encoding(false,true));saved=editor.Text;
                notice.Text="Exported a UTF-8 LRC file.";
            }catch{notice.Text="Could not export. Check the extension, content and file access.";}
        });
        var button=TextButton("Play",()=>{if(Active())library.Command("toggle",0);});button.MinWidth=80;
        bar.Children.Add(button);
        var time=Label("",15,true);time.Width=90;time.TextAlignment=TextAlignment.Right;DockPanel.SetDock(time,Dock.Right);bar.Children.Add(time);
        var seek=new Slider{Maximum=library.Duration,VerticalAlignment=VerticalAlignment.Center,Margin=new(16,0,0,0),IsMoveToPointEnabled=true};
        bool updating=false;
        seek.ValueChanged+=(_,_)=>{if(!updating&&Active())library.Command("seek",seek.Value);};
        bar.Children.Add(seek);
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};
        timer.Tick+=(_,_)=>{
            bool live=Active();
            button.IsEnabled=seek.IsEnabled=attach.IsEnabled=stampButton.IsEnabled=live;
            if(!live){time.Text="Detached";preview.Visibility=Visibility.Hidden;return;}
            preview.Visibility=Visibility.Visible;
            double now=library.Position;
            time.Text=TimeSpan.FromSeconds(now).ToString(now>=3600?@"h\:mm\:ss":@"mm\:ss\.ff");
            button.Content=library.Requested?"Pause":"Play";
            if(!seek.IsMouseCaptureWithin){updating=true;seek.Value=now;updating=false;}
            if(pending&&Environment.TickCount64-changed>=150){
                pending=false;
                try{preview.Reset(Lyrics.Parse(editor.Text));}
                catch{preview.Reset([]);notice.Text="Check the line length, file size and timestamps.";}
                emptyPreview.Visibility=preview.Lines.Length==0?Visibility.Visible:Visibility.Collapsed;
            }
            preview.Tick(now,p,accent);
        };
        window.PreviewKeyDown+=(_,a)=>{if(a.Key==Key.F8){a.Handled=true;if(!a.IsRepeat)Nudge(0,stamp:true);}};
        window.Closing+=(_,a)=>{if(!closing&&saved!=editor.Text&&!ConfirmWith(window,"Discard your edits?","Use on track or export to keep this version.","Discard"))a.Cancel=true;};
        window.Closed+=(_,_)=>{timer.Stop();studio=null;script=null;useStudio=null;};
        var previous=Lyrics.StudioDraft(target,library.Duration);
        if(previous!=null){
            editor.Text=previous;saved=editor.Text;
            notice.Text="Reopened your private copy. Export to keep a separate version.";
        }
        window.Show();editor.Focus();timer.Start();
    }
}
