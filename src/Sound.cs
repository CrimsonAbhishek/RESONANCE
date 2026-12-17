using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Dsp;

class Analyzer
{
    const int N = 2048;
    readonly float[] ring = new float[N];
    readonly Complex[] bins = new Complex[N];
    int count;
    double baseline, lastBeat;
    public volatile float Bass, Mid, High, Rms, Peak, Pulse;
    public long Received;
    public float Live => Environment.TickCount64 - System.Threading.Interlocked.Read(ref Received) < 350 ? 1 : 0;
    public void Feed(float sample, int rate, Preferences p)
    {
        ring[count++] = float.IsFinite(sample) ? Math.Clamp(sample, -1, 1) : 0;
        if (count < N) return; count = 0;
        double power = 0, peak = 0;
        for (int i = 0; i < N; i++)
        {
            var x = ring[i]; power += x * x; peak = Math.Max(peak, Math.Abs(x));
            bins[i].X = (float)(x * FastFourierTransform.HannWindow(i, N)); bins[i].Y = 0;
        }
        FastFourierTransform.FFT(true, 11, bins);
        double b = 0, m = 0, h = 0;
        for (int i = 1; i < N / 2; i++)
        {
            double e = bins[i].X * bins[i].X + bins[i].Y * bins[i].Y;
            int f = i * rate / N;
            if (f < 220) b += e; else if (f < 3000) m += e; else h += e;
        }
        double dt = (double)N / rate;
        float Smooth(float x, double y) => (float)(x + (y - x) * (1 - Math.Exp(-dt / (y > x ? p.Attack : p.Release))));
        Bass = Smooth(Bass, Math.Min(1, Math.Sqrt(b) * 10)); Mid = Smooth(Mid, Math.Min(1, Math.Sqrt(m) * 13)); High = Smooth(High, Math.Min(1, Math.Sqrt(h) * 22));
        Rms = (float)Math.Sqrt(power / N); Peak = (float)peak;
        double energy = Rms + Math.Sqrt(b); lastBeat += dt;
        if (energy > .012 && energy > baseline * 1.5 && lastBeat > .22) { Pulse = 1; lastBeat = 0; } else Pulse *= (float)Math.Exp(-dt / .23);
        baseline += (energy - baseline) * .08;
        System.Threading.Interlocked.Exchange(ref Received, Environment.TickCount64);
    }
}
class Sound : IDisposable
{
    public Analyzer Meter = new();
    public string Status = "Off";
    WasapiLoopbackCapture capture;
    MMDevice device;
    public string Id;
    long nextCheck;
    bool Changed()
    {
        if (Id != "" || Environment.TickCount64 < nextCheck) return false;
        nextCheck = Environment.TickCount64 + 3000;
        using var e = new MMDeviceEnumerator();
        using var d = e.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        return d.ID != device.ID;
    }
    public static Dictionary<string, string> Devices()
    {
        Dictionary<string, string> result = new() { { "", "Default output" } };
        try { using var e = new MMDeviceEnumerator(); foreach (var d in e.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)) { using (d) result[d.ID] = d.FriendlyName; } } catch { }
        return result;
    }
    public float Volume { get { try { return device.AudioEndpointVolume.MasterVolumeLevelScalar; } catch { return -1; } } set { try { device.AudioEndpointVolume.MasterVolumeLevelScalar = value; } catch { } } }
    public void Sync(Preferences p, bool active)
    {
        try
        {
            if (device == null || p.Device != Id || device.State != DeviceState.Active || Changed())
            {
                Dispose(); using var e = new MMDeviceEnumerator();
                device = p.Device == "" ? e.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia) : e.GetDevice(p.Device); Id = p.Device;
            }
            if (!active) { Stop(); return; }
            if (capture != null) return;
            capture = new WasapiLoopbackCapture(device);
            var f = capture.WaveFormat; int size = f.BitsPerSample / 8;
            if (size != 4 && size != 2) throw new NotSupportedException();
            capture.DataAvailable += (_, e) =>
            {
                for (int i = 0; i + f.BlockAlign <= e.BytesRecorded; i += f.BlockAlign)
                {
                    float sum = 0;
                    for (int j = i; j < i + f.BlockAlign; j += size) sum += size == 4 ? BitConverter.ToSingle(e.Buffer, j) : BitConverter.ToInt16(e.Buffer, j) / 32768f;
                    Meter.Feed(sum / f.Channels, f.SampleRate, p);
                }
            };
            capture.StartRecording(); Status = "Listening to system output";
        }
        catch { Dispose(); Status = "Output unavailable"; }
    }
    void Stop() { capture?.StopRecording(); capture?.Dispose(); capture = null; Status = "Off"; }
    public void Dispose() { Stop(); device?.Dispose(); device = null; }
}
