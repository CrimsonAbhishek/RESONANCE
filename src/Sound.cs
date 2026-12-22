using NAudio.CoreAudioApi;
using NAudio.Wave;

// A shorter shared-mode render buffer reduces the default loopback poll interval.
// Keep the stock WasapiLoopbackCapture as fallback for devices rejecting this size.
sealed class FastLoopback(MMDevice endpoint) : WasapiCapture(endpoint, false, 24)
{
    protected override AudioClientStreamFlags GetAudioClientStreamFlags()
        => AudioClientStreamFlags.Loopback | base.GetAudioClientStreamFlags();
}

sealed class Sound : IDisposable
{
    sealed record Dynamics(double Attack, double Release);
    sealed class Stream(WasapiCapture input, AudioFormat format)
    {
        public readonly WasapiCapture Input = input;
        public readonly Analyzer Meter = new();
        public volatile bool Ended;
        public volatile Dynamics Settings;
        public void Data(object sender, WaveInEventArgs e)
        {
            if (Ended) return;
            var d = Settings;
            format.Process(e.Buffer.AsSpan(0, e.BytesRecorded), Meter, d.Attack, d.Release);
        }
        public void Stopped(object sender, StoppedEventArgs e)
        {
            if (!Ended && e.Exception != null) Diagnostic.Event("audio.capture.stopped", e.Exception);
            Ended = true;
        }
    }

    Stream stream;
    ProcessMeter isolated;
    long nextProcess;
    MMDevice device;
    long nextCheck, retryAfter;
    bool useDefaultBuffer;
    public string Id { get; private set; }
    public Analyzer Meter { get; private set; } = new();
    public string Status { get; private set; } = "Off";
    public string Format { get; private set; } = "";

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
        try
        {
            using var e = new MMDeviceEnumerator();
            foreach (var d in e.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                using (d) result[d.ID] = d.FriendlyName;
        }
        catch (Exception ex) { Diagnostic.Event("audio.outputs", ex); }
        return result;
    }

    // This is always endpoint master volume. No per-application mixer access.
    public float Volume
    {
        get
        {
            try { return device?.AudioEndpointVolume.MasterVolumeLevelScalar ?? -1; }
            catch (Exception ex) { Diagnostic.Event("audio.volume.read", ex); return -1; }
        }
        set
        {
            if (device == null || !float.IsFinite(value)) return;
            try { device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(value, 0, 1); }
            catch (Exception ex) { Diagnostic.Event("audio.volume.set", ex); }
        }
    }

    public void Sync(Preferences p, bool active)
    {
        bool own = p.Library && !p.MixAudio && active;
        if (!own && isolated != null) { Stop(); nextProcess = 0; }
        if (own)
        {
            if (stream != null) Stop();
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348)) { Status = "Process audio unavailable · select Windows mix"; return; }
            if (isolated?.Failed == true) { Stop(); nextProcess = Environment.TickCount64 + 30000; }
            if (Environment.TickCount64 < nextProcess) { Status = "Process audio unavailable · select Windows mix"; return; }
            isolated ??= new ProcessMeter(p);
            System.Threading.Volatile.Write(ref isolated.Attack, p.Attack); System.Threading.Volatile.Write(ref isolated.Release, p.Release);
            Meter = isolated.Meter; Status = isolated.Running ? "RESONANCE only" : "Connecting to RESONANCE audio"; Format = "44100 Hz · stereo";
            return;
        }
        try
        {
            if (Id != p.Device)
            {
                Dispose();
                Id = p.Device;
                retryAfter = 0;
                useDefaultBuffer = false;
            }
            if (device == null && Environment.TickCount64 < retryAfter) return;
            if (device == null || device.State != DeviceState.Active || Changed())
            {
                Dispose();
                using var e = new MMDeviceEnumerator();
                device = p.Device.Length == 0 ? e.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                    : e.GetDevice(p.Device);
                if (device.State != DeviceState.Active || device.DataFlow != DataFlow.Render)
                    throw new InvalidOperationException("Select an active render endpoint.");
                nextCheck = Environment.TickCount64 + 3000;
                retryAfter = 0;
            }
            if (!active) { Stop(); return; }
            if (stream?.Ended == true)
            {
                Stop();
                useDefaultBuffer = true;
                retryAfter = Environment.TickCount64 + 1500;
                Status = "Output interrupted · retrying";
            }
            if (Environment.TickCount64 < retryAfter) return;
            if (stream != null)
            {
                var current = stream.Settings;
                if (current.Attack != p.Attack || current.Release != p.Release)
                    stream.Settings = new(p.Attack, p.Release);
                return;
            }
            if (!useDefaultBuffer)
            {
                try { Start(new FastLoopback(device), p); return; }
                catch (Exception ex)
                {
                    Diagnostic.Event("audio.shortBuffer", ex);
                    Stop();
                    useDefaultBuffer = true;
                }
            }
            Start(new WasapiLoopbackCapture(device), p);
        }
        catch (Exception ex)
        {
            Diagnostic.Event("audio.output", ex);
            Dispose();
            retryAfter = Environment.TickCount64 + 3000;
            Status = ex is NotSupportedException ? "Unsupported output format" : "Output unavailable · retrying";
        }
    }

    void Start(WasapiCapture input, Preferences p)
    {
        var wave = input.WaveFormat;
        if (!AudioFormat.TryRead(wave, out var format))
        {
            input.Dispose();
            throw new NotSupportedException();
        }
        var next = new Stream(input, format) { Settings = new(p.Attack, p.Release) };
        stream = next;
        input.DataAvailable += next.Data;
        input.RecordingStopped += next.Stopped;
        input.StartRecording();
        Format = $"{format.Rate} Hz · {format.Channels} ch · {format.Width * 8}-bit {(format.Float ? "float" : "PCM")}";
        Meter = next.Meter;
        Status = "Listening to system output";
    }

    void Stop()
    {
        if (isolated != null) { isolated.Dispose(); isolated = null; Meter = new(); }
        var old = stream;
        stream = null;
        Format = "";
        Status = "Off";
        if (old == null) return;
        old.Ended = true;
        old.Input.DataAvailable -= old.Data;
        old.Input.RecordingStopped -= old.Stopped;
        Meter = new();
        try { old.Input.StopRecording(); }
        catch (Exception ex) { Diagnostic.Event("audio.stop", ex); }
        try { old.Input.Dispose(); }
        catch (Exception ex) { Diagnostic.Event("audio.close", ex); }
    }

    public void Dispose()
    {
        Stop();
        var old = device;
        device = null;
        try { old?.Dispose(); }
        catch (Exception ex) { Diagnostic.Event("audio.endpoint.dispose", ex); }
    }
}
