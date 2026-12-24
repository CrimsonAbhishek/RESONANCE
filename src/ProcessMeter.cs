using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;
using System.Threading;

// Windows process-loopback activation is independent of the current endpoint.
// The callback only completes activation. Capture and FFT run on the worker.
[ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IActivation
{
    [PreserveSig] int GetActivateResult(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object activated);
}
[ComVisible(true), Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICompletion
{
    [PreserveSig] int ActivateCompleted(IActivation op);
}
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
sealed class Completion : ICompletion
{
    internal readonly TaskCompletionSource<IAudioClient> Ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int ActivateCompleted(IActivation op)
    {
        try
        {
            Marshal.ThrowExceptionForHR(op.GetActivateResult(out int hr, out var obj));
            Marshal.ThrowExceptionForHR(hr);
            if (!Ready.TrySetResult((IAudioClient)obj)) Marshal.ReleaseComObject(obj);
        }
        catch (Exception ex) { Ready.TrySetException(ex); }
        return 0;
    }
}
sealed class ProcessMeter : IDisposable
{
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    struct Prop { [FieldOffset(0)] public ushort type; [FieldOffset(8)] public int length; [FieldOffset(16)] public IntPtr data; }
    [DllImport("Mmdevapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int ActivateAudioInterfaceAsync(string path, ref Guid iid, ref Prop args, ICompletion callback, out IActivation op);
    readonly CancellationTokenSource stop = new();
    public readonly Analyzer Meter = new();
    public volatile bool Failed, Running;
    public double Attack, Release;
    readonly Action<byte[],int> speech;
    public ProcessMeter(Preferences p,Action<byte[],int> speech=null)
    {
        this.speech=speech;
        Attack = p.Attack; Release = p.Release;
        Finished = Task.Run(Run);
    }
    internal Task Finished {get;}
    int disposed;
    async Task Run()
    {
        var token = stop.Token;
        IActivation op = null;
        IntPtr data = Marshal.AllocCoTaskMem(12);
        var callback = new Completion();
        try
        {
            Marshal.Copy(new[] { 1, Environment.ProcessId, 0 }, 0, data, 3);
            var args = new Prop { type = 65, length = 12, data = data };
            var iid = typeof(IAudioClient).GUID;
            Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync(@"VAD\Process_Loopback", ref iid, ref args, callback, out op));
            using var pulse = new AutoResetEvent(false);
            // Cancel the handoff, not the native operation. Late results are released by Completion.
            using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(5));
            using var registration=limit.Token.Register(()=>callback.Ready.TrySetCanceled());
            using var client = new AudioClient(await callback.Ready.Task.ConfigureAwait(false));
            token.ThrowIfCancellationRequested();
            var wave = speech==null ? new WaveFormat(44100,16,2) : new WaveFormat(16000,16,1);
            var format = new AudioFormat(44100, 2, 2, false);
            client.Initialize(AudioClientShareMode.Shared, AudioClientStreamFlags.Loopback | AudioClientStreamFlags.EventCallback | AudioClientStreamFlags.AutoConvertPcm, 200000, 0, wave, Guid.Empty);
            client.SetEventHandle(pulse.SafeWaitHandle.DangerousGetHandle());
            using var capture = client.AudioCaptureClient;
            var buffer = new byte[44100 * 4];
            client.Start(); Running = true;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (!pulse.WaitOne(100)) continue;
                    while (!token.IsCancellationRequested && capture.GetNextPacketSize() > 0)
                    {
                        var samples = capture.GetBuffer(out int frames, out var flags);
                        try
                        {
                            int n = checked(frames * wave.BlockAlign);
                            if (n <= 0 || n > buffer.Length) continue;
                            if (flags.HasFlag(AudioClientBufferFlags.Silent)) Array.Clear(buffer, 0, n);
                            else Marshal.Copy(samples, buffer, 0, n);
                            if(speech!=null)speech(buffer,n);
                            else format.Process(buffer.AsSpan(0, n), Meter, Volatile.Read(ref Attack), Volatile.Read(ref Release));
                        }
                        finally { capture.ReleaseBuffer(frames); }
                    }
                }
            }
            finally { client.Stop(); }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            Failed = true; Diagnostic.Event("process.loopback", ex);
#if REVIEW
            File.AppendAllText("report.txt",$"Process capture {ex.GetType().Name} {ex.HResult:X} {ex.Message}\n");
#endif
        }
        finally
        {
            Running = false; callback.Ready.TrySetCanceled();
            if (op != null) Marshal.ReleaseComObject(op);
            Marshal.FreeCoTaskMem(data);
        }
    }
    public void Dispose(){
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        stop.Cancel();
        _=Finished.ContinueWith(_=>stop.Dispose(),TaskScheduler.Default);
    }
}
