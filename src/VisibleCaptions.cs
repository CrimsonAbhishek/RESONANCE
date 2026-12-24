using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows.Automation;

// Read only visible YouTube CC in one unambiguous, title-matched browser window.
// UI Automation calls can block. Never run them on the WPF dispatcher.
static class VisibleCaptions
{
    delegate bool Visit(nint hwnd,nint data);
    [DllImport("user32")]static extern bool EnumWindows(Visit callback,nint data);
    [DllImport("user32")]static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32")]static extern bool IsIconic(nint hwnd);
    [DllImport("user32")]static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(nint hwnd,StringBuilder buffer,int count);
    public static string Browser(string source)=>source.ToLowerInvariant() switch {
        var id when id.Contains("brave")=>"brave",
        var id when id.Contains("msedge")||id.Contains("microsoftedge")=>"msedge",
        var id when id.Contains("chrome")=>"chrome",_=>null};
    static nint Match(string browser,string title)
    {
        nint found=0;
        var s=new StringBuilder(640);
        EnumWindows((h,_)=>{
            if(!IsWindowVisible(h)||IsIconic(h)||GetWindowText(h,s,s.Capacity)==0)return true;
            var label=s.ToString();
            if(!label.Contains("YouTube") || LiveCaptionClock.CleanTitle(label)!=title)return true;
            GetWindowThreadProcessId(h,out uint pid);
            try {using var proc=Process.GetProcessById((int)pid);if(proc.ProcessName!=browser)return true;}
            catch{return true;}
            if(found!=0){found=0;return false;}
            found=h;return true;
        },0);
        return found;
    }
    static PropertyCondition Class(string value)=>new(AutomationElement.ClassNameProperty,value);
    static PropertyCondition TypeOf(ControlType value)=>new(AutomationElement.ControlTypeProperty,value);
    public static (string Text,string Status) Read(string browser,string title)
    {
        var absent=((string)null,"Browser source unavailable");
        nint h=Match(browser,title);
        if(h==0)return absent;
        const TreeScope scope=TreeScope.Descendants;
        var doc=AutomationElement.FromHandle(h)?.FindFirst(scope,TypeOf(ControlType.Document));
        if(doc==null || doc.Current.IsOffscreen)return (null,"Caption access interrupted");
        if(LiveCaptionClock.CleanTitle(doc.Current.Name)!=title ||
           doc.GetCurrentPropertyValue(ValuePattern.ValueProperty) is not string address ||
           !Uri.TryCreate(address,UriKind.Absolute,out var url) || url.Scheme!="https" ||
           url.Host is not ("www.youtube.com" or "youtube.com" or "music.youtube.com") || url.AbsolutePath!="/watch")return absent;
        var cc=doc.FindFirst(scope,Class("ytp-subtitles-button ytp-button"));
        if(cc==null)return (null,"Caption access interrupted");
        if(!cc.Current.IsEnabled ||
            cc.GetCurrentPropertyValue(TogglePattern.ToggleStateProperty) is not ToggleState.On)
            return (null,"Enable CC in browser");
        var groups=doc.FindAll(scope,new OrCondition(Class("caption-window ytp-caption-window-bottom"),
            Class("caption-window ytp-caption-window-top"),Class("caption-window"),
            Class("caption-window ytp-caption-window-bottom ytp-caption-window-rollup"),
            Class("caption-window ytp-caption-window-top ytp-caption-window-rollup")));
        var lines=new List<string>();
        foreach(AutomationElement group in groups)
        {
            var bounds=group.Current.BoundingRectangle;
            if(group.Current.IsOffscreen || bounds.IsEmpty)continue;
            // Roll-up CC exposes adjacent words as separate accessible runs.
            // Keep their actual spacing and line breaks, excluding clipped history.
            var row=new StringBuilder();
            double y=double.NaN;
            foreach(AutomationElement line in group.FindAll(scope,TypeOf(ControlType.Text)))
            {
                var rect=line.Current.BoundingRectangle;
                if(line.Current.IsOffscreen || rect.IsEmpty)continue;
                double mid=rect.Top+rect.Height/2;
                if(mid<bounds.Top || mid>bounds.Bottom)continue;
                if(Math.Abs(mid-y)>rect.Height*.55){lines.Add(row.ToString().Trim());row.Clear();}
                y=mid;
                string text=line.Current.Name;
                if(text==null || row.Length+text.Length>800 || lines.Count>=5)return absent;
                row.Append(text);
            }
            if(row.Length>0)lines.Add(row.ToString().Trim());
        }
        if(doc.GetCurrentPropertyValue(ValuePattern.ValueProperty) as string!=address || IsIconic(h))return absent;
        return (string.Join("\n",lines),lines.Count==0?"Waiting for captions":"Caption recognition active · observed");
    }
}
public partial class Player
{
    // Chromium may stop updating the accessibility tree behind a rectangular
    // opaque window. Keep a small real rounded boundary on our own HWND only.
    [DllImport("gdi32")] static extern IntPtr CreateRoundRectRgn(int x,int y,int right,int bottom,int w,int h);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32")] static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool redraw);
    (int Width,int Height) appliedBoundary;
    void CaptionBoundary()
    {
        if(!IsLoaded || WindowState==WindowState.Minimized)return;
        bool active=BrowserMode && (p.BrowserAccess || p.BrowserBridge) && !ExplicitText;
        if(!active && appliedBoundary==default)return;
        var box=Native.Bounds(this);
        var size=active?(box.Width,box.Height):default;
        if(size==appliedBoundary || box.Width<10 || box.Height<10)return;
        var region=active?CreateRoundRectRgn(0,0,box.Width+1,box.Height+1,6,6):IntPtr.Zero;
        if(active && region==IntPtr.Zero)return;
        var previous=appliedBoundary;
        appliedBoundary=size;
        if(SetWindowRgn(new WindowInteropHelper(this).Handle,region,true)==0)
        {
            appliedBoundary=previous;
            if(active)DeleteObject(region);
        }
    }
    CancellationTokenSource observer;
    string observing;
    double lastObservedAt, lastSample, lastChange;
    string expiredText;
    double interruptedAt=-1;
    void StopObserved()
    {
        observer?.Cancel();observer=null;observing=null;
        if(!fromPipe)EndLive();
    }
    void SyncObserved()
    {
        var browser=VisibleCaptions.Browser(media.Source);
        if(!p.BrowserAccess || browser==null || fromPipe){
            StopObserved();
            if(!p.BrowserAccess && !p.BrowserBridge && result?.Lines.Length==0)empty.Text=result.Status;
            return;
        }
        string key=media.Source+"|"+track.Key;
        if(observing==key)return;
        StopObserved();observing=key;expiredText=null;interruptedAt=-1;
        var title=LiveCaptionClock.CleanTitle(track.Title);
        var owner=observer=new CancellationTokenSource();
        BridgeStatus("Waiting for captions");
        _=Task.Run(async ()=>{
            try
            {
                while(!owner.IsCancellationRequested)
                {
                    double began=Now;
                    (string Text,string Status) sample;
                    try {sample=VisibleCaptions.Read(browser,title);}
                    catch {sample=(null,"Caption access interrupted");}
                    if(owner.IsCancellationRequested)break;
                    await Dispatcher.InvokeAsync(()=>{
                        if(owner!=observer || !BrowserMode || !p.BrowserAccess || ExplicitText || fromPipe ||
                            key!=media.Source+"|"+track.Key)return;
                        if(Now-began>1.5){EndLive();BridgeStatus("Browser source unavailable");return;}
                        if(sample.Status=="Caption access interrupted"){
                            if(interruptedAt<0)interruptedAt=Now;
                            if(Now-interruptedAt<.8)return;
                        }else interruptedAt=-1;
                        BridgeStatus(sample.Status);
                        if(sample.Text==null){EndLive();expiredText=null;return;}
                        double now=Now, at=Media.Clock(position,now-positionAt,media.Rate,media.Playing,media.Duration);
                        bool jump=at<lastObservedAt-.2 || at-lastObservedAt>(now-lastSample)*Math.Max(1,media.Rate)+.65;
                        lastObservedAt=at;lastSample=now;
                        if(jump || sample.Text!=expiredText)expiredText=null;
                        if(expiredText!=null){BridgeStatus("Waiting for fresh captions");return;}
                        if(!jump && showingLive && previousText==sample.Text){
                            if(media.Playing && sample.Text.Length>0 && at-lastChange>15){
                                expiredText=sample.Text;
                                ShowLive("",at,at,"Waiting for fresh captions",false,true);
                            }
                            return;
                        }
                        lastChange=at;
                        jump|=!media.Playing;
                        ShowLive(sample.Text,at,at,sample.Status,false,jump);
                    });
                    await Task.Delay(sample.Text==null?700:135,owner.Token);
                }
            }
            catch(OperationCanceledException){}
            finally {owner.Dispose();}
        });
    }
}
