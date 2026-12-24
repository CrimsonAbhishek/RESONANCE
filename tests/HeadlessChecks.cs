using System.Net.Http;
using System.Net;
using System.Text.Json;
public partial class Player
{
    // No desktop, device, network or owner's profile is accessed.
    static int Headless()
    {
        using var output=new StreamWriter("results.txt");
        void Assert(bool ok,string label){
            if(!ok)throw new Exception(label);
            output.WriteLine("PASS "+label);
        }
        try{
            foreach(var w in new[]{300,640,1200})
                Assert(!FillAllowed(0,w,w,1920,1080,false)&&!FillAllowed(2,w,w,1920,1080,false),"no soft fill "+w);
            Assert(FillAllowed(0,3200,1800,1920,1080,false),"wide high resolution");
            Assert(!FillAllowed(0,3200,3200,1920,1080,false)&&FillAllowed(2,3200,3200,1920,1080,false),"explicit square crop");
            Assert(!FillAllowed(2,3200,1800,1920,1080,true),"restricted provenance");
            Assert(!FillAllowed(0,3200,1800,3840,2160,false),"physical display pixels");
            Assert(Library.Next(1,2,0,true)==-1&&Library.Next(1,2,1,true)==0&&Library.Next(0,2,2,true)==0&&Library.Next(0,2,2,false)==1,"repeat and manual advancement");
            Assert(Audius.Transient(new HttpRequestException())&&Audius.Transient(new HttpRequestException("",null,HttpStatusCode.BadGateway))&&!Audius.Transient(new HttpRequestException("",null,HttpStatusCode.Forbidden)),"bounded network recovery policy");
            var song=new Listing("Aa","Bb","Day","Author","test","",20,"","Audius");
            Assert(Audius.SameTrack(song,song)&&!Audius.SameTrack(null,song)&&!Audius.SameTrack(song with {Handle="other"},song)&&!Audius.SameTrack(song with {Version="Cover"},song),"reject changed listing");
            using var doc=JsonDocument.Parse("{\"is_available\":true,\"is_streamable\":false}");
            Assert(Audius.Parse(doc.RootElement)==null,"no playback after access loss");
            Assert(Choreography.RightToLeft("رات")&&Choreography.RightToLeft("ليلة")&&!Choreography.RightToLeft("ਰਾਤ")&&!Choreography.RightToLeft("रात"),"writing direction");
            var parsed=Lyrics.Parse("[00:01]पहली रात\n[00:04]<00:04>One <00:05>day");
            Assert(parsed.Length==2&&parsed[0].Words.Length==0&&parsed[1].Words.Length==2,"no fabricated word timings");
            Assert(ArchiveArtwork.Identity=="https://github.com/CrimsonAbhishek/RESONANCE"&&ProviderRules.Metadata("LyricsClientContact")==ArchiveArtwork.Identity,"public identification");
            Assert(!FillAllowed(0,1920,1080,1536*1.5,864*1.5,false)
                &&FillAllowed(0,1920,1080,1536*1.25,864*1.25,false),"physical viewport with 125 and 150 percent DPI");
            var crop=Crop(3200,3200,16d/9,.5,1);
            Assert(crop.Height==1800&&crop.Y==1400&&crop.Width==3200,"focal framing");
            var text="[00:00]एक रात\n[00:04]چاند کہاں؟\n[00:08]ਰਾਹ\n[00:10]صباح، مساء\n[00:14]एक रात\n[00:17]Light!";
            var score=Director.Score(Lyrics.Parse(text));
            Assert(score.Length==6&&score.Distinct().Count()>=3&&score[0]==score[4]&&
                score.Reverse().SequenceEqual(Director.Score(Lyrics.Parse(text)).Reverse()),"repeated multilingual motifs and reverse seek");
            var stamp=Lyrics.Anchor("","<00:03>Early <00:04>call",3);
            var edit=Lyrics.Shift(stamp,-.1);
            Assert(edit=="[00:02.900]<00:02.900>Early <00:03.900>call"&&Lyrics.Parse(edit)[0].Words.Length==2,"enhanced stamp and export");
            Assert(Lyrics.Anchor("[offset:200]","Quiet",2.5)=="[00:02.700]Quiet","stamp with file offset");
            Assert(Lyrics.Anchor("",edit,4)=="[00:04.000]<00:04.000>Early <00:05.000>call","restamp retains relative timings");
            var tempoLine=Lyrics.Parse("[00:00]Running down the coastline\n[00:03]Rest");
            Assert(Director.Score(tempoLine,144)[0]==2&&Director.Score(tempoLine,65)[0]==9,"tempo tag changes cut without changing cue timing");
            Assert(SceneDue(.009,0,1d/96,1d/96)&&!SceneDue(.0069,0,1d/96,1d/96),"accept jittered callback but limit normal 144 Hz input");
            Assert(!SceneDue(.015,0,1d/30,1d/30),"keep idle and performance caps");
            using var match=JsonDocument.Parse("""{"trackName":"रात","artistName":"A, B","albumName":"Collection","duration":180,"syncedLyrics":"[00:01]Test"}""");
            var testTrack=new Track("रात (feat. B)","A","Single",null);
            Assert(LrcLib.Score(match.RootElement,testTrack,180)>0,"featured credit and release alias");
            Assert(LrcLib.Score(match.RootElement,testTrack with{Album="Live"},180)<0&&LrcLib.Score(match.RootElement,testTrack with{Artist="C"},180)<0,"reject different artist or live edition");
            using var singleCredit=JsonDocument.Parse("""{"trackName":"Song","artistName":"Composer, Singer","albumName":"","duration":272,"plainLyrics":"Original fixture"}""");
            var credit=new Track("Song","Composer","Film [Deluxe Edition]",null);
            Assert(LrcLib.Match(singleCredit.RootElement,credit,274,false).Lines.Length==1 &&
                LrcLib.Score(singleCredit.RootElement,credit,276)<0,"single primary credit without album, bounded duration");
            var video=new Track("A – रात (Official Video) [HD]","Channel","",null);
            var clean=BrowserSong.Identify(video,"chrome.exe");
            Assert(clean?.Title=="रात" && clean.Artist=="A" && clean.Video,"browser regional title and artist");
            Assert(BrowserSong.Identify(new("गीत","कलाकार - Topic","",null),"msedge.exe")?.Artist=="कलाकार","YouTube Music Topic");
            Assert(BrowserSong.Identify(new("Song","Singer","",null),"YouTube Music")?.Title=="Song","music app tags");
            Assert(BrowserSong.Identify(video with {Title="News - Episode 2 (Official Video)"},"firefox.exe")==null &&
                BrowserSong.Identify(video with {Title="Channel - Field notes", Artist=""},"Chrome")==null,"reject nonmusic browser titles");
            Assert(BrowserSong.Identify(video,"Spotify.exe")==video,"Spotify metadata unchanged");
            Assert(BrowserSong.Identify(video with {Title="A - Night (Live) [Official Video]"},"Chrome").Title=="Night (Live)","retain edition");
            using var entry=JsonDocument.Parse("""{"trackName":"रात","artistName":"A","duration":180,"syncedLyrics":"[00:01]Test"}""");
            Assert(LrcLib.Score(entry.RootElement,clean,193)>0 && LrcLib.Score(entry.RootElement,clean,218)<0 &&
                LrcLib.Score(entry.RootElement,clean with{Video=false},193)<0,"bounded introduction allowance limited to video");
            var srt=Captions.Parse("1\n00:00:01,500 --> 00:00:03,000\nहवा\nwind\n\n2\n00:00:02,000 --> 00:00:04,100\nبادل");
            Assert(srt.Length==4 && srt[1].Text=="हवा\nwind\nبادل" && srt[2].Text=="بادل" && srt[3].Text=="" && srt[3].At==4.1,"SRT overlaps and exact endings");
            var vtt=Captions.Parse("WEBVTT\n\n1\n00:01.000 --> 00:02.300 align:start\n<i>One</i> &amp; two\n\n00:05.100 --> 00:06.800\nThree");
            Assert(vtt[0].Text=="One & two" && vtt[Choreography.Find(vtt,4)].Text=="" && Choreography.Find(vtt,1.2)==0,"VTT tags, gap and backward seek");
            Assert(Captions.Parse("0:00:00.100,0:00:01.200\nMorning")[1].At==1.2 &&
                Captions.Parse("[00:01] First\n[00:04] Second")[1].At==4,"SBV and timestamped transcript");
            Assert(LrcLib.Canon(BrowserSong.VersionKey("Night (Remastered 2021)"))==LrcLib.Canon(BrowserSong.VersionKey("Night - 2021 Remaster")) &&
                LrcLib.Canon(BrowserSong.VersionKey("Night (Remastered 2021)"))!="night","remaster normalization preserves version");
            Assert(Media.Clock(12,2,1.5,true,100)==15 && Media.Clock(12,2,1.5,false,100)==12 &&
                Media.Clock(12,2,1,true,100)==14,"caption clock respects rate pause and resume");
            var testedVideo=BrowserSong.Identify(new("Ehsaas (Video) Faheem Abdullah | Credits","Label","",null),"Brave");
            Assert(testedVideo is {Title:"Ehsaas", Artist:"Faheem Abdullah", Video:true},"video artist before credits");
            const string aliases="""[{"trackName":"Ehsaas","artistName":"Faheem Abdullah","albumName":"A","duration":271,"syncedLyrics":"[00:01]Test"},{"trackName":"Ehsaas","artistName":"Faheem Abdullah","albumName":"B","duration":271,"syncedLyrics":"[00:01]Test"}]""";
            using var both=JsonDocument.Parse(aliases);
            using var other=JsonDocument.Parse(aliases.Replace("B\",\"duration\":271,\"syncedLyrics\":\"[00:01]","B\",\"duration\":271,\"syncedLyrics\":\"[00:02]"));
            Assert(LrcLib.Match(both.RootElement,testedVideo,270.181,false).Lines.Length==1 &&
                LrcLib.Match(other.RootElement,testedVideo,270.181,false).Miss,"duplicate labels only with identical timing");
            var cc=new LiveCaptionClock();
            var packet=new BridgeFrame(Guid.NewGuid(),1,1,10000,"Ehsaas - YouTube",3,270,1.5,false,false,false,true,"hi",
                [new("रात\nSky",2,4),new("रात\nSky",2,4),new("Moon",3,5)]);
            Assert(cc.Accept(packet,0,10000) && cc.Matches(testedVideo,270) && !cc.Matches(video,270) &&
                cc.Position(1)==4.5 && cc.TextAt(3)=="रात\nSky\nMoon" && cc.TextAt(4)=="Moon" &&
                cc.TextAt(5)=="" && !cc.Fresh(3),"caption identity rate Unicode duplicates overlap gaps and timeout");
            Assert(!cc.Accept(packet,1,10100) && !cc.Accept(packet with {Sequence=2,Session=Guid.NewGuid()},1,10100)
                && !cc.Accept(packet with {Sequence=2},3,13000) && !(packet with {Enabled=false}).Valid(10000)
                && !(packet with {Cues=[new("bad",5,6)]}).Valid(10000),"reject replay cross-session stale hidden and future cues");
            Assert(cc.Accept(packet with {Sequence=2,Paused=true},1,10100) && cc.Position(2)==3 &&
                cc.Accept(packet with {Sequence=3,Waiting=true},2,10200) && cc.Position(3)==3 &&
                cc.Accept(packet with {Sequence=4,Generation=2,At=1,Seeking=true,Cues=[]},3,10300) &&
                !cc.Accept(packet with {Sequence=5},4,10400),"pause buffer and backward seek reject obsolete generation");
            return 0;
        }catch(Exception ex){output.WriteLine("FAIL "+ex);return 1;}
    }
}
