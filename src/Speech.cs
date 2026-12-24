using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Optional runtime kept out of the application bundle. Only pinned archives
// are accepted. Run from a fresh private folder, never a user-provided command.
static class Speech
{
    const string Model = "BE07E048E1E599AD46341C8D2A135645097A538221678B7ACDD1B1919C6E1B21";
    const string Cpu = "B1514EBC099765E39FA37EB780B92A140A94C86BB0B3B3D98226B38825979732";
    const string Gpu = "54A3C012E6C567E2E8BED874CDF49C55F018EC8D90BB5D5271568AA573291B2D";
    const string Releases = "https://github.com/ggml-org/whisper.cpp/releases/download/v1.8.2/";
    internal static string Root => Path.Combine(Preferences.Root,"Speech-1.8.2");
    static string FileFor(string key)=>Path.Combine(Root,key+(key==Model?".bin":".zip"));
    public static bool Installed => File.Exists(FileFor(Model)) && File.Exists(FileFor(Cpu));
    static async Task<bool> Verified(string path,string hash,CancellationToken token)
    {
        if(!File.Exists(path))return false;
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream,token).ConfigureAwait(false))==hash;
    }
    internal static async Task Install(bool gpu,IProgress<string> status,CancellationToken token)
    {
        Directory.CreateDirectory(Root);
        using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(12)};
        async Task Fetch(string name,string url,string key,long max)
        {
            var dest=FileFor(key);
            status.Report("Checking "+name);
            if(await Verified(dest,key,token))return;
            var tmp=dest+Guid.NewGuid()+".part";
            try
            {
                using var response=await http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token);
                response.EnsureSuccessStatusCode();
                using var input=await response.Content.ReadAsStreamAsync(token);
                using(var output=File.Create(tmp))
                {
                    byte[] buffer=new byte[81920];
                    int read;long next=0;
                    while((read=await input.ReadAsync(buffer,token))>0)
                    {
                        if(output.Length+read>max)throw new InvalidDataException();
                        await output.WriteAsync(buffer.AsMemory(0,read),token);
                        if(output.Length>=next){status.Report($"{name} · {output.Length/1000000d:0.0} MB");next=output.Length+500000;}
                    }
                }
                if(!await Verified(tmp,key,token))throw new InvalidDataException("Checksum mismatch");
                File.Move(tmp,dest,true);
            }
            finally{ File.Delete(tmp); }
        }
        await Fetch("CPU runtime",Releases+"whisper-bin-x64.zip",Cpu,4000000);
        await Fetch("Multilingual Tiny","https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-tiny.bin",Model,78000000);
        if(gpu)await Fetch("CUDA 12.4",Releases+"whisper-cublas-12.4.0-bin-x64.zip",Gpu,460000000);
    }
    internal static async Task<string> Prepare(bool gpu,CancellationToken token)
    {
        if(!await Verified(FileFor(Model),Model,token))throw new InvalidDataException();
        var key=gpu?Gpu:Cpu;
        using var file=File.OpenRead(FileFor(key));
        if(Convert.ToHexString(await SHA256.HashDataAsync(file,token))!=key)throw new InvalidDataException();
        file.Position=0;
        using var zip=new ZipArchive(file,ZipArchiveMode.Read);
        string dir=Path.Combine(Root,Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            foreach(var entry in zip.Entries)
            {
                token.ThrowIfCancellationRequested();
                if(entry.Name!="whisper-cli.exe" && !entry.Name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase))continue;
                if(!Regex.IsMatch(entry.Name,@"^[\w.-]+$"))throw new InvalidDataException();
                entry.ExtractToFile(Path.Combine(dir,entry.Name));
            }
            return dir;
        }
        catch { Cleanup(dir);throw; }
    }
    internal static void Cleanup(string dir)
    {
        try{if(dir!=null && Path.GetDirectoryName(dir)==Root && Guid.TryParseExact(Path.GetFileName(dir),"N",out _))Directory.Delete(dir,true);}
        catch(IOException){}
        catch(UnauthorizedAccessException){}
    }
    internal static async Task<string> Recognize(string dir,byte[] wav,bool translate,bool gpu,CancellationToken token)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(25));
        var ct=timeout.Token;
        var info=new ProcessStartInfo(Path.Combine(dir,"whisper-cli.exe")){
            WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8};
        foreach(var arg in new[]{"-m",FileFor(Model),"-t","4","-l","auto","-np","-of","unused","-f","-"})info.ArgumentList.Add(arg);
        if(translate)info.ArgumentList.Add("-tr");
        if(!gpu)info.ArgumentList.Add("-ng");
        ct.ThrowIfCancellationRequested();
        using var proc=Process.Start(info);
        using var registration=ct.Register(()=>{try{if(!proc.HasExited)proc.Kill(true);}catch(Exception){}});
        var errors=proc.StandardError.ReadToEndAsync(ct);
        var output=proc.StandardOutput.ReadToEndAsync(ct);
        try {await proc.StandardInput.BaseStream.WriteAsync(wav,ct);}
        finally {proc.StandardInput.Close();}
        await proc.WaitForExitAsync(ct);
        await errors;
        if(proc.ExitCode!=0)throw new InvalidOperationException();
        return await output;
    }
    public static bool HasGpu => File.Exists(FileFor(Gpu));
}

// One running inference and one waiting four-second block. No PCM touches disk.
sealed class SpeechSession : IDisposable
{
    readonly CancellationTokenSource stop=new();
    readonly System.Threading.Channels.Channel<byte[]> queue=System.Threading.Channels.Channel.CreateBounded<byte[]>(
        new System.Threading.Channels.BoundedChannelOptions(1){ FullMode=System.Threading.Channels.BoundedChannelFullMode.DropOldest });
    readonly byte[] pcm=new byte[16000*2*4];
    int used;
    public SpeechSession(Preferences prefs,Action<string,string> deliver)
    {
        var token=stop.Token;
        bool translate=prefs.TranslateSpeech;
        _=Task.Run(async ()=>
        {
            string dir=null;
            bool gpu=Speech.HasGpu;
            try
            {
                using var meter=new ProcessMeter(prefs,Accept);
                try{dir=await Speech.Prepare(gpu,token);}
                catch(Exception) when(gpu && !token.IsCancellationRequested){gpu=false;dir=await Speech.Prepare(false,token);}
                while(!token.IsCancellationRequested)
                {
                    var read=queue.Reader.ReadAsync(token).AsTask();
                    if(await Task.WhenAny(meter.Finished,read)!=read)throw new IOException();
                    var wav=await read;
                    string raw;
                    try{raw=await Speech.Recognize(dir,wav,translate,gpu,token);}
                    catch(Exception) when(gpu && !token.IsCancellationRequested)
                    {
                        Speech.Cleanup(dir);dir=null;gpu=false;
                        dir=await Speech.Prepare(false,token);
                        raw=await Speech.Recognize(dir,wav,translate,false,token);
                    }
                    var segments=Regex.Matches(raw,@"(?m)^\[(\d+:\d+:\d+\.\d+) --> (\d+:\d+:\d+\.\d+)\]\s*([^\r\n]+)");
                    var text=string.Join(" ",segments.Select(m=>m.Groups[3].Value.Trim()));
                    if(!token.IsCancellationRequested)deliver(text,"Live AI captions · "+(gpu?"CUDA":"CPU")+" · delayed");
                }
            }
            catch(Exception) when(token.IsCancellationRequested){}
            catch(Exception e){Diagnostic.Event("speech",e);deliver(null,"Live AI unavailable · check runtime and process capture");}
            finally{Speech.Cleanup(dir);}
        });
    }
    void Accept(byte[] data,int length)
    {
        int index=0;
        while(index<length)
        {
            int take=Math.Min(length-index,pcm.Length-used);
            Buffer.BlockCopy(data,index,pcm,used,take);used+=take;index+=take;
            if(used!=pcm.Length)continue;
            used=0;
            // Discard digital silence rather than feeding it to the decoder.
            bool audible=false;
            for(int i=0;i<pcm.Length;i+=2)
                if(Math.Abs((int)BitConverter.ToInt16(pcm,i))>16){audible=true;break;}
            if(!audible)continue;
            using var stream=new MemoryStream();
            using(var writer=new NAudio.Wave.WaveFileWriter(stream,new NAudio.Wave.WaveFormat(16000,16,1)))
                writer.Write(pcm,0,pcm.Length);
            queue.Writer.TryWrite(stream.ToArray());
        }
    }
    public void Dispose(){stop.Cancel();queue.Writer.TryComplete();stop.Dispose();}
}
