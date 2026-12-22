using System.Threading;
sealed partial class Library
{
    sealed class Hold : IOnlineMusic
    {
        internal TaskCompletionSource<Uri> Pending = new();
        public Task<Uri> Resolve(Listing song,CancellationToken t)=>Pending.Task;
        public Task<BrowseResult> Page(string q,string k,string id,int offset,CancellationToken token)=>throw new NotSupportedException();
    }
    internal static async Task Probe(Action<string,bool> check)
    {
        var gate=new Hold();
        var db=new Library(()=>{},_=>{},gate);
        db.timeoutMs=300;
        var remote=new Listing("Aa","Bb","Day","Author","test","",20,"","Audius").Song();
        db.Connect();db.Start(remote,[remote,remote]);
        db.Command("pause",0);db.Command("pause",0);
        await Task.Delay(450);
        check("paused opening preserved",db.work!=null&&!db.wantsPlay);
        db.Command("play",0);db.Command("play",0);
        await Task.Delay(650);
        bool expired=db.work==null;
        db.Disconnect();gate.Pending.TrySetException(new IOException());
        await Task.Delay(80);
        check("stale error after revoke",!db.Playing&&db.State=="Ready");
        db.Close();
        check("resumed opening timeout",expired);
    }
}
