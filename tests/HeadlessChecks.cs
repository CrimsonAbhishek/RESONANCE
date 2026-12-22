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
            return 0;
        }catch(Exception ex){output.WriteLine("FAIL "+ex);return 1;}
    }
}
