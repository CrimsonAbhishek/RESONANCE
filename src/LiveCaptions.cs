sealed class LiveCaptionClock
{
    public BridgeFrame Frame {get;private set;}
    double received;
    public bool Fresh(double now)=>Frame!=null && now-received<2.4;
    public double Position(double now) => Frame.At + (Frame.Paused || Frame.Waiting ? 0 : Math.Max(0,now-received)*Frame.Rate);
    public void Clear()=>Frame=null;
    public bool Accept(BridgeFrame next,double now,long utc)
    {
        if(!next.Valid(utc) || Frame!=null && (next.Session!=Frame.Session || next.Sequence<=Frame.Sequence ||
            next.Generation<Frame.Generation || next.Sent<Frame.Sent))return false;
        Frame=next;
        received=now-Math.Clamp((utc-next.Sent)*.001,0,.35);
        return true;
    }
    public static string CleanTitle(string value)=>LrcLib.Canon(System.Text.RegularExpressions.Regex.Replace(value??"",
        @"(?i)^\(\d+\)\s*|\s*[-–—]\s*YouTube(?: Music)?(?:\s*[-–—]\s*(?:Brave|Google Chrome|Microsoft Edge))?\s*$",""));
    public bool Matches(Track track,double duration)
    {
        if(Frame==null || track==null || string.IsNullOrWhiteSpace(track.Title))return false;
        var title=CleanTitle(Frame.Title);
        return title.Length>0 && title==CleanTitle(track.Title) &&
            (Frame.Duration==0 || duration<=0 || Math.Abs(Frame.Duration-duration)<1.1);
    }
    public string TextAt(double pos)=>string.Join("\n",Frame.Cues.Where(c=>c.Start<=pos && !(pos>=c.End))
        .Select(c=>c.Text.Trim()).Where(t=>t.Length>0).Distinct());
}

public partial class Player
{
    CaptionPipe captionPipe;
    readonly LiveCaptionClock liveClock=new();
    bool showingLive, fromPipe;
    string liveSource, liveKey, captionStatus="Browser source unavailable";
    double liveStart, liveStop=double.PositiveInfinity;
    string previousText="";
    Verse previousCue;
    LookupResult fallback;
    string browserStatus="Browser source unavailable";
    string MissingText(string ordinary)=>BrowserMode && (p.BrowserAccess || p.BrowserBridge) && !ExplicitText &&
        browserStatus is "Waiting for captions" or "Enable CC in browser" or "Browser source unavailable"
        ? browserStatus+"\n"+ordinary : ordinary;
    TextBlock bridgeHint;
    bool BrowserMode => !Inactive && !p.Library && track!=null && track.Stream==null &&
        BrowserSong.IsBrowser(media.Source) && p.TextMode is 0 or 2;
    bool ExplicitText => fallback?.ImportedCaption==true || fallback?.Status=="Local lyrics";
    void BridgeStatus(string value)
    {
        if(browserStatus==value)return;
        browserStatus=value;
        if(bridgeHint!=null)bridgeHint.Text=value;
        if(!showingLive && result?.Lines.Length==0)empty.Text=MissingText(result.Status);
    }
    void EnableCompanion(bool enable)
    {
        if(enable && !ConfirmWith(prefs,"Connect browser captions?",
            "Register this copy as a native messaging host for Brave, Chrome and Edge for this Windows account. Share only permitted captions using the extension. Disable here before moving the app.","Register"))return;
        try
        {
            CaptionPipe.Register(enable);
            p.BrowserBridge=enable;
            Save();StartBridge();RenderSettings();
        }
        catch(Exception ex){Diagnostic.Event("bridge.register",ex);Notice("Could not register the browser companion");}
    }
    void StartBridge()
    {
        captionPipe?.Dispose();captionPipe=null;liveClock.Clear();
        if(fromPipe)EndLive();
        if(!p.BrowserBridge || Inactive)return;
        BridgeStatus("Waiting for captions");
        CaptionPipe instance=null;
        instance=new CaptionPipe(packet=>{
            if(!Dispatcher.HasShutdownStarted)Dispatcher.Invoke(()=>{if(instance==captionPipe)BrowserPacket(packet);});
        });
        captionPipe=instance;
    }
    void BrowserPacket(BridgeFrame packet)
    {
        if(packet==null)
        {
            liveClock.Clear();if(fromPipe)EndLive();
            BridgeStatus("Browser source unavailable");return;
        }
        if(!BrowserMode || ExplicitText){liveClock.Clear();return;}
        var prior=liveClock.Frame;
        if(!liveClock.Accept(packet,Now,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))return;
        if(!liveClock.Matches(track,media.Duration) || !packet.Enabled)
        {
            if(fromPipe)EndLive();
            if(observer==null)BridgeStatus(!packet.Enabled?"Enable CC in browser":"Waiting for matching browser video");
            return;
        }
        StopObserved();
        bool reset=packet.Seeking || (packet.Paused && packet.At!=prior?.At) || packet.Seeking!=prior?.Seeking || prior==null || prior.Generation!=packet.Generation ||
            prior.Title!=packet.Title || packet.At<prior.At-.15 || Math.Abs(packet.At-prior.At)>3;
        var cue=packet.Cues.OrderByDescending(x=>x.Start).FirstOrDefault();
        string status="Browser captions connected"+(packet.Language==""?"":" · "+packet.Language);
        ShowLive(liveClock.TextAt(packet.At),cue?.Start??packet.At,packet.At,status,true,reset);
    }
    void ShowLive(string text,double start,double at,string status,bool pipe,bool reset)
    {
        if(!BrowserMode || ExplicitText)return;
        bool fresh=reset || !showingLive || fromPipe!=pipe || liveKey!=track.Key || liveSource!=media.Source;
        if(fresh){previousText="";previousCue=null;}
        var until=pipe && text!="" ? liveClock.Frame.Cues.Where(c=>c.End>at)
            .Select(c=>c.End.Value).DefaultIfEmpty(double.PositiveInfinity).Min() : double.PositiveInfinity;
        if(!fresh && text==previousText && (text=="" || start==liveStart) && status==captionStatus && until==liveStop)return;
        bool progressive=!fresh && previousCue!=null && (start==liveStart ||
            text.StartsWith(previousText,StringComparison.Ordinal) && at-liveStart<1.5);
        var lines=new List<Verse>();
        if(!fresh && !progressive && previousCue!=null && previousCue.At<start-.04 && text!="")
            lines.Add(previousCue);
        if(!fresh && text=="" && previousCue!=null && at>previousCue.At+.04)
        {
            lines.Add(previousCue);
            lines.Add(new(at,"",[]){Caption=true});
        }
        previousCue=text==""?null:new Verse(progressive?previousCue.At:start,text,[]){Caption=true};
        if(previousCue!=null)lines.Add(previousCue);
        if(double.IsFinite(until) && previousCue!=null && until>previousCue.At)
            lines.Add(new(until,"",[]){Caption=true});
        previousText=text;liveStart=start;liveStop=until;
        showingLive=true;fromPipe=pipe;liveKey=track.Key;liveSource=media.Source;captionStatus=status;
        BridgeStatus(status);
        Receive(new(lines.ToArray(),text==""?"Waiting for captions":status));
        verses.Live=true;
    }
    void EndLive()
    {
        if(!showingLive)return;
        showingLive=fromPipe=false;previousText="";previousCue=null;verses.Live=false;
        if(!Inactive && liveKey==track?.Key && liveSource==media.Source)
            Receive(fallback??new([],"Waiting for captions"));
        else verses.Reset([]);
    }
    void ResetBridge()
    {
        fallback=null;
        StopObserved();liveClock.Clear();EndLive();
    }
    void CheckBridge()
    {
        CaptionBoundary();
        if(!BrowserMode || ExplicitText)
        {
            liveClock.Clear();BridgeStatus("Browser source unavailable");StopObserved();
            EndLive();return;
        }
        if(showingLive && (liveSource!=media.Source || liveKey!=track?.Key))EndLive();
        if(!fromPipe && showingLive && Now-lastSample>2.4){BridgeStatus("Browser source unavailable");EndLive();}
        SyncObserved();
        if(fromPipe && !liveClock.Fresh(Now)){EndLive();BridgeStatus("Browser source unavailable");}
    }
    double TextPosition(double pos,double now)
    {
        if(!showingLive)return pos+(offsetKey==null?p.Offset:library.Data.Offsets.GetValueOrDefault(offsetKey,p.Offset));
        if(!fromPipe || liveClock.Frame==null)return Math.Max(liveStart,pos);
        double at=liveClock.Position(now);
        if(at>=liveStop)
        {
            var active=liveClock.Frame.Cues.Where(c=>c.Start<=at && !(at>=c.End));
            ShowLive(liveClock.TextAt(at),active.Select(c=>c.Start).DefaultIfEmpty(at).Max(),at,captionStatus,true,false);
        }
        return at;
    }
}
