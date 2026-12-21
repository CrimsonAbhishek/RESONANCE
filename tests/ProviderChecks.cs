using System.Text.Json;
using System.Net.Http;
using System.Threading;
public partial class Player {
    sealed class CoverFixture : IArtworkProvider {
        public int Calls;
        public TaskCompletionSource<ArtworkResult> Waiting=new();
        public TaskCompletionSource Entered=new();
        public Task<ArtworkResult> Find(Track t,double s,int p,CancellationToken ct){
            Calls++;Entered.TrySetResult();
            return Waiting.Task;
        }
    }
    sealed class TestTime : TimeProvider {
        public int Minutes;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UnixEpoch.AddMinutes(Minutes);
    }
    sealed class Catalogue(byte[] png):HttpMessageHandler {
        public int count;
        public bool correctHeaders=true;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken token) {
            bool metadata=r.RequestUri.Host=="musicbrainz.org";count++;
            string id=r.Headers.UserAgent.ToString();
            correctHeaders &= id.StartsWith(ProviderRules.Application) && id.Contains("studio.invalid")==metadata;
            var message=new HttpResponseMessage();
            if(metadata)message.Content=new StringContent("""{"recordings":[{"score":100,"length":60000,"title":"Study","artist-credit":[{"name":"Studio"}],"releases":[{"status":"Official","id":"11223344-abcd-4567-89ab-0123456789ab","title":"Edition","release-group":{"id":"11223344-aaaa-4567-89ab-0123456789ab","primary-type":"Album"},"media":[{"format":"Digital Media","track":[{"title":"Study","length":60000}]}]}]}]}""",System.Text.Encoding.UTF8,"application/json");
            else{
                message.Content=new ByteArrayContent(png);message.Content.Headers.ContentType=new("image/png");
                message.Headers.CacheControl=new(){NoStore=true};
            }
            return Task.FromResult(message);
        }
    }
    async Task ProviderChecks(){
        var cue=Lyrics.Parse("[00:01]<00:01>Hello, <00:02>there!<00:03>\n[00:03]\n[00:04]ਸਤ ਸ੍ਰੀ ਅਕਾਲ\n[00:04]नमस्ते");
        Check("end mark, punctuation and whitespace",cue[0].Words.Length==2&&cue[0].Words[0].Text=="Hello, "&&cue[0].Text=="Hello, there!");
        Check("timed rest and simultaneous translations",cue[1].Text==""&&cue[2].Text=="ਸਤ ਸ੍ਰੀ ਅਕਾਲ\nनमस्ते");
        Check("combining mark cannot split across cues",Lyrics.Parse("[00:01]<00:01>e<00:02>\u0301x")[0].Words.Length==0);
        Check("overlapping word times rejected",Lyrics.Parse("[00:00]<00:00>a <00:06>b\n[00:05]next")[0].Words.Length==0);
        bool blocked=false;
        try{Lyrics.Parse(new string('a',4097));}catch(FormatException){blocked=true;}
        Check("oversized lyric input rejected",blocked);
        var t=new Track("Study","Studio","Edition",null);
        Lyrics.StoreImport(t,"[00:01]owner",61.49);
        for(int i=0;i<102;i++)Lyrics.Store(t with{Title="Managed"+i},"[00:01]cache",60);
        Check("eviction bounded, versioned imports separate",Directory.GetFiles(Lyrics.Saved,"*.lrc").Length==100&&Lyrics.LoadImport(t,61.51).Length==1&&Lyrics.LoadImport(t,69).Length==0);
        Lyrics.ClearCache();
        Check("clear preserves imports",Directory.GetFiles(Lyrics.Saved,"*.lrc").Length==0&&Lyrics.LoadImport(t,61.49)[0].Text=="owner");
        using var response=new HttpResponseMessage();
        response.Headers.CacheControl=new(){NoStore=true};
        using var doc=JsonDocument.Parse("""{"artistName":"Studio","trackName":"Study","albumName":"Edition","duration":60,"plainLyrics":"Study"}""");
        var answer=LrcLib.Match(doc.RootElement,t,60,ProviderRules.MayCache(response));
        Check("no-store result cannot be saved",answer.Lines.Length==1&&!answer.Cacheable&&!answer.Storable&&answer.Raw==null);
        Check("remaster and artist checks",LrcLib.Score(doc.RootElement,t with{Album="Edition (Remaster)"},60)<0&&ProviderRules.Artists("A feat. B","A, B")&&!ProviderRules.Artists("A","A, B"));
        var fixture=new Fake();var clock=new TestTime();var engine=new Discovery(fixture,clock);
        t=t with{Title="absent"};
        await engine.Request(t,60.49,true,_=>{});clock.Minutes=9;await engine.Request(t,60.51,true,_=>{});
        Check("stable request across rounding boundary",fixture.Calls==1);
        clock.Minutes=11;await engine.Request(t,60.51,true,_=>{});
        Check("negative entry expires",fixture.Calls==2);
        BitmapSource Solid(byte channel)=>BitmapSource.Create(36,36,96,96,PixelFormats.Gray8,null,Enumerable.Repeat(channel,1296).ToArray(),36);
        var original=Solid(32);var other=Solid(234);
        Check("wrong artwork rejected",ArchiveArtwork.Agrees(original,Solid(35))&&!ArchiveArtwork.Agrees(original,other));
        var invalid=new byte[300];invalid[0]=invalid[2]=255;invalid[1]=216;
        Check("malformed JPEG rejected",ArchiveArtwork.Decode(invalid,"image/jpeg",1200)==null&&ArchiveArtwork.Decode(invalid,"image/png",1200)==null);
        var uri=new Uri("https://coverartarchive.org/release/123/front-1200");
        Check("archive redirect is release-bound and HTTPS",ArchiveArtwork.ImageLocation(uri,new Uri("http://ia800.archive.org/123"),"123")?.Scheme=="https"&&ArchiveArtwork.ImageLocation(uri,new Uri("https://invalid.example/123"),"123")==null&&ArchiveArtwork.ImageLocation(uri,new Uri("https://archive.org/456"),"123")==null);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(512,512,96,96,PixelFormats.Gray8,null,Enumerable.Repeat((byte)32,512*512).ToArray(),512)));
        using var buffer=new MemoryStream();png.Save(buffer);original.Freeze();other.Freeze();
        var catalogue=new Catalogue(buffer.ToArray());
        using var http=new HttpClient(catalogue);
        var archive=new ArchiveArtwork(http,"studio.invalid");
        var metadata=new Track("Study","Studio","Edition",original);
        var high=await archive.Find(metadata,60,1200,default);
        Check("controlled provider upgrade, provenance and headers",catalogue.count==2&&catalogue.correctHeaders&&high.Art?.PixelWidth==512&&high.Remote&&high.ReleaseId.EndsWith("89ab")&&!high.Cacheable);
        var wrong=await archive.Find(metadata with{Album="Edition Deluxe"},60,1200,default);
        Check("deluxe edition blocks cover request",catalogue.count==3&&wrong.Art==original&&!wrong.Remote);
        var alternate=await archive.Find(metadata with{Art=other},60,1200,default);
        Check("wrong image falls back to original",alternate.Art==other&&!alternate.Remote);
        var provider=new CoverFixture();var covers=new ArtworkDiscovery(provider);ArtworkResult last=null;
        t=t with{Art=original};
        await covers.Request(t,60,1200,false,x=>last=x);
        Check("no network without opt-in",provider.Calls==0&&last.Art==original);
        var pending=covers.Request(t,60,1200,true,x=>last=x);
        await provider.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        covers.UseOriginal(t,x=>last=x);provider.Waiting.SetResult(new(other,"stale",true));await pending;
        await covers.Request(t,60,1200,true,x=>last=x);
        Check("reject late cover and honor local override",provider.Calls==1&&last.Art==original&&!last.Remote);
    }
}
