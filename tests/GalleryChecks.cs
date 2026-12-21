public partial class Player {
    async Task Gallery(Track slow,Track loser) {
        Switch();Topmost=true;Activate();
        p.OnlineArtwork=true;
        async Task Lookup(Track t,double sec,string name){
            media.Track=t;media.Duration=sec;seek.Maximum=sec;total.Text=TimeText(sec);UpdateTrack();
            await artwork.Request(t,sec,media.DecodeSize,true,ArtResult,true,media.Source);
            await Task.Delay(1320);
            Log($"{t.Title} · {provenance} · remote={fromNetwork} · {activeArt?.PixelWidth} px");
            WindowState=WindowState.Normal;Wake();await Task.Delay(1200); Shot(root,name+(fromNetwork?"-HD":"-Local"));
        }
        await Lookup(slow,432.56,"Cover-01");
        Present(1);await Task.Delay(900);Shot(root,"Cover-Cinema");
        artwork.UseOriginal(slow,ArtResult);await Task.Delay(990);Shot(root,"Cover-Reverted");
        Present(0);await Lookup(loser,223,"Cover-02");
        WindowState=WindowState.Normal;Log(Diagnostic.Report());p.OnlineArtwork=false;artwork.Clear();
        var notion=Archived("../../r10/visual/Session.png",27,78,400);
        if(notion!=null){
            media.Track=new("Notion","The Rare Occasions","Notion",notion);media.Duration=195;total.Text=TimeText(195);seek.Maximum=195;UpdateTrack();await Task.Delay(1530);Wake(); Shot(root,"Canvas-Notion");}
        media.Track=slow;media.Duration=432.56;seek.Maximum=432.56;total.Text=TimeText(432.56);UpdateTrack();
        for(int i=0;i<7;i++){
            p.SetLook(i);Apply();Wake();await Task.Delay(1230);Shot(root,$"Preset-{i+1:D2}");
        }
        WindowState=WindowState.Normal;p.SetLook(0);p.Centered=true;Present(0);await Task.Delay(900);Shot(root,"Centered");
        p.Centered=false;Present(2);position=2.84;
        int id=0;
        foreach(var line in new[]{"सूरज ढले, नदी अभी जागती है","ਰਾਤ ਦੀ ਚੁੱਪ ਵਿੱਚ, ਚਾਨਣ ਦੀ ਲਹਿਰ","يمر الضوء بهدوء، فوق المدينة","静かな街に、光が戻る","Dans la lumière, les feuilles dansent"}){
            p.Style=(new[]{0,2,7,10,4})[id];SetLyrics(Lyrics.Parse("[00:02]"+line+"\n[00:06]…"));
            Wake();await Task.Delay(600);Shot(root,$"Writing-{++id:D2}");
        }
        p.ManualPalette=true;p.First="#1789AE";p.Second="#F0AA53";p.Style=0;
        SetLyrics(Lyrics.Parse("[00:02]At every turn, a new horizon"));await Task.Delay(1360);Shot(root,"Canvas-Custom");
        p.LyricBackdrop=3;Apply();await Task.Delay(510);Shot(root,"Theatre-Minimal");
        p.LyricBackdrop=0;p.ManualPalette=false;Present(0);
        foreach(var (w,h) in new[]{(900,540),(770,530),(380,610)}){
            WindowState=WindowState.Normal;Native.Move(this,new(120,100,w,h));Wake();await Task.Delay(1000);Log($"requested {w}x{h} captured {ActualWidth}x{ActualHeight} state {WindowState}");Shot(root,$"Window-{w}");
        }
        Log("PASS gallery");
    }
}
