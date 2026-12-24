using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

record BridgeCue(string Text, double Start, double? End);
record BridgeFrame(Guid Session, long Sequence, int Generation, long Sent, string Title, double At,
    double Duration, double Rate, bool Paused, bool Waiting, bool Seeking, bool Enabled, string Language, BridgeCue[] Cues)
{
    public bool Valid(long now) =>
        Session != Guid.Empty && Sequence > 0 && Generation>0 && Sent>=now-2300 && Sent<=now+500 &&
        Title is { Length: >0 and <=400 } && !Title.Any(char.IsControl) &&
        Language is { Length: <=32 } && Language.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-') &&
        At is >=0 and < 1e8 && Rate is >=0 and <=16 && Duration is >=0 and < 1e8 &&
        (Duration==0 || At<=Duration+1) && Cues is { Length: <=8 } && (Enabled || Cues.Length==0) &&
        Cues.All(c=> c?.Text is {Length:<=1600} && !c.Text.Any(x=>char.IsControl(x)&&x!='\n'&&x!='\r'&&x!='\t') &&
            c.Start>=0 && c.Start<=At && (c.End==null||c.End>At && c.End<1e8)) &&
        Cues.Sum(c=>c.Text.Length)<=4000;
}

sealed class CaptionPipe : IDisposable
{
    const string Host="org.resonance.captionbridge";
    const string Origin="chrome-extension://oenigbapnehfmdimhmhabchgcgipanml/";
    static readonly string[] Vendors=[@"Google\Chrome",@"BraveSoftware\Brave-Browser",@"Microsoft\Edge"];
    static string PipeName => "RESONANCE-cc-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.ProcessPath.ToUpperInvariant())))[..20];
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web){
        MaxDepth=5,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true,NumberHandling=JsonNumberHandling.Strict,
        PropertyNameCaseInsensitive=false };
    [DllImport("kernel32")]static extern bool GetNamedPipeClientProcessId(SafePipeHandle handle,out int pid);
    [DllImport("kernel32")]static extern bool GetNamedPipeServerProcessId(SafePipeHandle handle,out int pid);
    static bool SameBinary(int id)
    {
        using var peer=Process.GetProcessById(id);
        return string.Equals(peer.MainModule.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase);
    }
    public static void Register(bool enable)
    {
        string file=Path.Combine(Preferences.Root,Host+".json");
        if(enable)
        {
            Directory.CreateDirectory(Preferences.Root);
            File.WriteAllText(file,JsonSerializer.Serialize(new {name=Host,description="RESONANCE Caption Bridge",
                path=Environment.ProcessPath,type="stdio",allowed_origins=new[]{Origin}}));
        }
        foreach(string vendor in Vendors)
        {
            string path=@"Software\"+vendor+@"\NativeMessagingHosts\"+Host;
            if(enable){using var key=Registry.CurrentUser.CreateSubKey(path);key.SetValue("",file);}
            else
            {
                using var key=Registry.CurrentUser.OpenSubKey(path);
                if(key?.GetValue("") as string==file)Registry.CurrentUser.DeleteSubKey(path,false);
            }
        }
        if(!enable && File.Exists(file))File.Delete(file);
    }
    static async Task<byte[]> Packet(Stream stream,CancellationToken ct)
    {
        var size=new byte[4];
        await stream.ReadExactlyAsync(size,ct);
        int n=BinaryPrimitives.ReadInt32LittleEndian(size);
        if(n is <2 or >32768)throw new InvalidDataException();
        var data=new byte[n+4];size.CopyTo(data,0);
        await stream.ReadExactlyAsync(data.AsMemory(4),ct);
        return data;
    }
    public static bool Relay(string[] args)
    {
        if(!args.Any(x=>x.StartsWith("chrome-extension://",StringComparison.Ordinal)))return false;
        if(!args.Contains(Origin))return true;
        try
        {
            using var input=Console.OpenStandardInput();
            using var pipe=new NamedPipeClientStream(".",PipeName,PipeDirection.Out,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
            pipe.Connect(3500);
            if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out int id)||!SameBinary(id))return true;
            while(true)
            {
                var data=Packet(input,CancellationToken.None).GetAwaiter().GetResult();
                pipe.Write(data);
            }
        }
        catch(Exception){ /* Native host shutdown, never write diagnostics to stdout. */ }
        return true;
    }
    readonly CancellationTokenSource close=new();
    readonly Task worker;
    public CaptionPipe(Action<BridgeFrame> receive)
    {
        var token=close.Token;
        worker=Task.Run(async ()=>
        {
            while(!token.IsCancellationRequested)
            {
                try
                {
                    using var pipe=new NamedPipeServerStream(PipeName,PipeDirection.In,1,PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly|PipeOptions.FirstPipeInstance);
                    await pipe.WaitForConnectionAsync(token);
                    if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out int id)||!SameBinary(id))continue;
                    Guid? session=null;long last=0;int generation=0;
                    while(!token.IsCancellationRequested)
                    {
                        using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);
                        limit.CancelAfter(8000);
                        byte[] data=await Packet(pipe,limit.Token);
                        var frame=JsonSerializer.Deserialize<BridgeFrame>(data.AsSpan(4),Json);
                        if(frame==null||!frame.Valid(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))break;
                        session??=frame.Session;
                        if(session!=frame.Session||frame.Sequence<=last||frame.Generation<generation)continue;
                        last=frame.Sequence;generation=frame.Generation;receive(frame);
                    }
                }
                catch(Exception e) when(!token.IsCancellationRequested)
                {
                    if(e is not EndOfStreamException)Diagnostic.Event("caption.pipe",e);
                    await Task.Delay(400,token);
                }
                finally { if(!token.IsCancellationRequested)receive(null); }
            }
        });
    }
    public void Dispose(){close.Cancel();_=worker.ContinueWith(_=>close.Dispose(),TaskScheduler.Default);}
}
