using System.Threading;

public partial class Player
{
    readonly string[] TextModes=["Automatic","Lyrics","Captions","Live AI"];
    Button textMode;
    TextBlock setupText;
    CancellationTokenSource setupCancel;
    string speechStatus=Speech.Installed?"Whisper Tiny installed":"Optional · downloads from GitHub and Hugging Face";
    bool speechAllowed, speechRequested;
    SpeechSession speech;
    double speechAt, speechPosition;
    bool Eligible => !Inactive && p.Library && track?.LocalPath!=null && track.Stream==null &&
        library.CurrentSong?.Remote==null && library.CurrentSong?.Path==track.LocalPath;

    async void SetupSpeech() => await Setup(false);
    async Task Setup(bool gpu)
    {
        if(setupCancel!=null){setupCancel.Cancel();return;}
        setupCancel=new();
        var current=setupCancel;
        void Status(string text){speechStatus=text;if(setupText!=null)setupText.Text=text;}
        if(prefs!=null)RenderSettings();
        try
        {
            await Speech.Install(gpu,new Progress<string>(s=>{if(setupCancel==current)Status(s);}),current.Token);
            Status("Whisper Tiny verified · "+(Speech.HasGpu?"CUDA with CPU fallback":"CPU"));
        }
        catch(OperationCanceledException){Status("Setup cancelled or timed out");}
        catch(Exception ex){Diagnostic.Event("speech.setup",ex);Status("Setup failed · check network, disk and package integrity");}
        finally{current.Dispose();setupCancel=null;if(!closing && prefs!=null)RenderSettings();}
    }
    void AuthorizeSpeech()
    {
        if(!Speech.Installed){Notice("Install Whisper in Settings · Lyrics");return;}
        speechAllowed=ConfirmWith(prefs??this,"Local speech recognition",
            "Use RESONANCE process audio only for authorized local files this session? Automatic mode can fall back to recognition. No desktop mix, microphone, audio files or cloud processing. Results are delayed and may be inaccurate.","Enable");
    }
    void ChooseText(int mode)
    {
        if(mode==3 && !speechAllowed)
        {
            AuthorizeSpeech();
            if(!speechAllowed)return;
        }
        p.TextMode=mode;StopSpeech();Save();Discover(true);
    }
    void StopSpeech()
    {
        speechRequested=false;
        speech?.Dispose();speech=null;
    }
    void ResolveText(LookupResult r)
    {
        if(Inactive)return;
        fallback=r;
        if(showingLive && BrowserMode && !ExplicitText)return;
        if(showingLive)EndLive();
        StopSpeech();
        if(p.TextMode==3 || (p.TextMode==0 && speechAllowed && Eligible &&
            (r.Lines.Length==0 || double.IsNaN(r.Lines[0].At)) && !r.Status.StartsWith("Searching")))
        {
            speechRequested=speechAllowed && Eligible;
            Receive(new([],!Eligible?"Live AI · local files only":!speechAllowed?"Enable speech in Settings · Lyrics":"Listening · RESONANCE only"));
            SpeechClock();
            return;
        }
        Receive(r);
    }
    void SpeechClock()
    {
        if(!speechRequested)return;
        if(!Eligible){StopSpeech();return;}
        bool seek=Math.Abs(media.Position-speechPosition-(Now-speechAt))>1;
        speechPosition=media.Position;speechAt=Now;
        if(!media.Playing || seek)
        {
            speech?.Dispose();speech=null;
            if(seek && media.Playing)Receive(new([],"Listening · RESONANCE only"));
            if(!media.Playing)return;
        }
        if(speech!=null)return;
        SpeechSession session=null;
        session=new SpeechSession(p,(text,status)=>Dispatcher.InvokeAsync(()=>
        {
            if(session!=speech || !Eligible || !media.Playing || !library.Playing)return;
            if(text==null){StopSpeech();Receive(new([],status));return;}
            double at=library.Position+library.Data.Offsets.GetValueOrDefault(track.Key,p.Offset);
            Receive(new([new Verse(at,text,[]){Caption=true},new Verse(at+4.5,"",[]){Caption=true}],status));
        }));
        speech=session;
    }
}
