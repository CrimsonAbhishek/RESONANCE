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
            return 0;
        }catch(Exception ex){output.WriteLine("FAIL "+ex);return 1;}
    }
}
