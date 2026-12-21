using System.Diagnostics;
public partial class Player{
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Timing {
        public uint size,rate,denominator;
        public ulong period;
        public uint compose,divisor;
        public ulong vblank,refresh;
        public uint dxRefresh;
        public ulong qpc,frame;
        public uint present;
        public ulong refreshFrame,submitted;
        public uint dxSubmitted;
        public ulong confirmed;
        public uint dxConfirmed;
        public ulong refreshConfirmed;
        public uint dxRefreshConfirmed;
        public ulong late;
        public uint outstanding;
        public ulong displayed,qpcDisplayed,refreshDisplayed,complete,qpcComplete,pending,qpcPending,countDisplayed,countComplete,countPending,available,dropped,missed,nextDisplayed,nextPresented,refreshesDisplayed,refreshesPresented,started,received,drawn,buffers;
    }
    [DllImport("dwmapi")]static extern int DwmGetCompositionTimingInfo(IntPtr hwnd,ref Timing value);
    static Timing Dwm(){
        Timing t=new(){size=(uint)Marshal.SizeOf<Timing>()};
        if(DwmGetCompositionTimingInfo(IntPtr.Zero,ref t)!=0)return default;
        return t;
    }
    [DllImport("winmm")]static extern uint timeBeginPeriod(uint milliseconds);
    [DllImport("winmm")]static extern uint timeEndPeriod(uint milliseconds);
    // This experiment is compiled out of shipping builds.
    async Task CompareClocks(Func<string,int,Task> measure){
        foreach(int method in new[]{0,1,2,3,4,0,1,2,3,4}){
            bool dual=method==1;
            var pulse=new System.Windows.Media.Animation.DoubleAnimation(.98,1,TimeSpan.FromSeconds(8)){RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever,AutoReverse=true};
            var timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(7)};
            bool acquired=false;
            try{
                if(method==3)living.BeginAnimation(OpacityProperty,pulse);
                if(method!=0&&method!=3){
                    acquired=timeBeginPeriod(1)==0;
                    if(!acquired){Log("Timer precision request declined");continue;}
                    if(dual||method==4){if(method==4){CompositionTarget.Rendering-=Frame;timer.Interval=TimeSpan.FromMilliseconds(8);}timer.Tick+=Frame;timer.Start();}
                }
                await measure(method==3?"Canvas WPF motion":method==4?"Canvas timer only":dual?"Canvas dual 7ms":method==2?"Canvas precision":"Canvas unified",3200);
            }finally{
                timer.Stop();timer.Tick-=Frame;if(method==4&&acquired)CompositionTarget.Rendering+=Frame;
                if(method==3)living.BeginAnimation(OpacityProperty,null);
                if(acquired)timeEndPeriod(1);
            }
        }
    }
    async Task SymphonyChecks(){
        ChoreographyChecks();
        await PlaybackChecks();await ProviderChecks();
        Check("keyboard Space keeps button and slider behavior",FocusConsumes(Key.Space,new Button())&&FocusConsumes(Key.Left,new Slider())&&!FocusConsumes(Key.Space,null));
        foreach(string bad in new[]{"{\"Displays\":null}","{\"Displays\":{\"x\":null}}","{\"Schema\":42}","{\"Flow\":1e300}","{\"Core\":1,\"Core\":2}","{\"Shows\":3,\"Brightness\":-1}"}){
            File.WriteAllText("bad.json",bad);bool rejected=false;
            try{Preferences.Read("bad.json");}catch{rejected=true;}Check("reject invalid settings shape or range",rejected);
        }
        File.WriteAllText("old.json","{\"Online\":true,\"Mode\":6,\"Style\":8,\"OnlineArtwork\":true}");
        var prior=Preferences.Read("old.json");Check("0.10 keeps lyric consent without enabling artwork",prior.Online&&!prior.OnlineArtwork&&prior.Style==8&&prior.Mode==6);
        for(int i=0;i<7;i++){
            var look=new Preferences{Reduce=true,ReduceFlash=true};look.SetLook(i);
            Check("preset "+Preferences.Looks[i]+" respects consent and accessibility",!look.Online&&!look.OnlineArtwork&&look.Reduce&&look.ReduceFlash);
        }
        var area=Native.Fit(new(-2600,-50,1800,1000),new(-1440,-500,1440,1920));
        Check("negative portrait restore",area.Left==-1440&&area.Top==-50&&area.Width==1440);
        int generation=epoch;
        var delayed=Task.Delay(45);
        locked=true;Sync();locked=false;Sync();await delayed;
        Check("old refresh rejected after unlock",!CanFinish(generation));
        generation=epoch;suspended=true;Sync();suspended=false;Sync();
        Check("old refresh rejected after resume",!CanFinish(generation));
        WindowState=WindowState.Minimized;await Task.Delay(260);
        Check("no render subscription or native motion minimized",!subscribed&&!breathing);
        WindowState=WindowState.Normal;await Task.Delay(240);Check("render subscription restored",subscribed);
        var gray=BitmapSource.Create(16,16,96,96,PixelFormats.Gray8,null,Enumerable.Repeat((byte)139,256).ToArray(),16);
        var test=AlbumTones.Read(gray,default);var map=new int[512];test.Ramp(map,new(),false);
        Check("monochrome remains neutral",test.Mono&&map.All(i=>Math.Abs((i&255)-((i>>16)&255))<2));
        test.Ramp(map,new(){MonoAccent=true},false);Check("monochrome accent is opt in",map.Any(i=>Math.Abs((i&255)-((i>>16)&255))>45));
        var before=activeArt;SetArt(gray);SetArt(null);await Task.Delay(720);
        Check("outdated background work discarded",activeArt==null&&haze.Source==null&&lastCover.Source==null&&lastCinema.Source==null);SetArt(before);
        Check("no unmanaged scheduler in production",!typeof(Player).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Any(f=>f.Name=="pulse"));
    }
}
