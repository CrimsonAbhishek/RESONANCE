using System.Buffers.Binary;
using NAudio.Dsp;
using NAudio.Wave;

// WAVEFORMATEXTENSIBLE integer samples are left-aligned within the container, so scaling
// by container width is valid for e.g. 24 significant bits in a 32-bit PCM word.
internal readonly record struct AudioFormat(int Rate, int Channels, int Width, bool Float)
{
    static readonly Guid Pcm = new("00000001-0000-0010-8000-00aa00389b71");
    static readonly Guid FloatPcm = new("00000003-0000-0010-8000-00aa00389b71");

    public static bool TryRead(WaveFormat format, out AudioFormat result)
    {
        result = default;
        if (format == null || format.Channels is < 1 or > 32 ||
            format.SampleRate is < 8000 or > 384000) return false;
        var code = format.Encoding;
        if (code == WaveFormatEncoding.Extensible)
        {
            if (format is not WaveFormatExtensible ext) return false;
            if (ext.SubFormat == Pcm) code = WaveFormatEncoding.Pcm;
            else if (ext.SubFormat == FloatPcm) code = WaveFormatEncoding.IeeeFloat;
            else return false;
        }
        bool floating = code == WaveFormatEncoding.IeeeFloat;
        if (floating ? format.BitsPerSample is not (32 or 64) :
            code != WaveFormatEncoding.Pcm || format.BitsPerSample is not (8 or 16 or 24 or 32)) return false;
        int width = format.BitsPerSample / 8;
        if (format.BlockAlign != width * format.Channels) return false;
        result = new(format.SampleRate, format.Channels, width, floating);
        return true;
    }

    internal float Sample(ReadOnlySpan<byte> data)
    {
        if (Float)
        {
            double value = Width == 4 ? BinaryPrimitives.ReadSingleLittleEndian(data)
                : BinaryPrimitives.ReadDoubleLittleEndian(data);
            return double.IsFinite(value) ? (float)Math.Clamp(value, -1, 1) : 0;
        }
        return Width switch
        {
            1 => (data[0] - 128) / 128f,
            2 => BinaryPrimitives.ReadInt16LittleEndian(data) / 32768f,
            3 => (data[0] | data[1] << 8 | (sbyte)data[2] << 16) / 8388608f,
            4 => BinaryPrimitives.ReadInt32LittleEndian(data) / 2147483648f,
            _ => 0
        };
    }

    public void Process(ReadOnlySpan<byte> data, Analyzer sink, double attack, double release)
    {
        int stride = Width * Channels;
        if (stride <= 0) return;
        sink.BeginBlock(Rate, attack, release);
        // Preserve per-channel energy even if opposite-phase content cancels in the FFT mix.
        for (int start = 0; start <= data.Length - stride; start += stride)
        {
            float sum = 0, squares = 0, peak = 0;
            for (int offset = start; offset < start + stride; offset += Width)
            {
                float x = Sample(data.Slice(offset, Width));
                sum += x;
                squares += x * x;
                peak = Math.Max(peak, Math.Abs(x));
            }
            sink.Push(sum / Channels, squares / Channels, peak);
        }
    }
}

internal readonly record struct AudioLevels(float Bass, float Mid, float High, float Pulse,
    float Peak, float Rms, float Energy, float Live);

// Single producer on the capture worker. The dispatcher reads one coherent snapshot and
// never holds the publication lock during FFT, endpoint calls or drawing.
sealed class Analyzer
{
    const int N = 2048, Hop = N / 2;
    static readonly float[] window = Enumerable.Range(0, N)
        .Select(i => (float)FastFourierTransform.HannWindow(i, N)).ToArray();
    readonly float[] ring = new float[N];
    readonly Complex[] bins = new Complex[N];
    readonly object sync = new();
    int write, available, hop, rate, envelope, period;
    double baseline, lastBeat = 1, previousEnergy, power, attack, release;
    float bass, mid, high, pulse, peak, energy;
    long received;
    AudioLevels latest;

    public AudioLevels Snapshot
    {
        get
        {
            lock (sync)
            {
                long age = Environment.TickCount64 - received;
                if (age >= 350) return default;
                return latest with { Live = latest.Live * Math.Clamp((350 - age) / 220f, 0, 1) };
            }
        }
    }
    public float Live => Snapshot.Live;
    public float Rms => Snapshot.Rms;
    public float Bass => Snapshot.Bass;
    public float Mid => Snapshot.Mid;
    public float High => Snapshot.High;
    public float Peak => Snapshot.Peak;
    public float Pulse => Snapshot.Pulse;
    public float Energy => Snapshot.Energy;

    internal void BeginBlock(int sampleRate, double attackSeconds, double releaseSeconds)
    {
        // WASAPI can stop delivering packets during silence. Do not splice old samples
        // onto the next sound when the endpoint becomes active again.
        if (rate != sampleRate || received != 0 && Environment.TickCount64 - received > 350)
        {
            Array.Clear(ring);
            rate = sampleRate;
            period = Math.Max(1, (int)Math.Round(rate * .005));
            write = available = hop = envelope = 0;
            peak = pulse = bass = mid = high = energy = 0;
            baseline = previousEnergy = power = 0;
            lastBeat = 1;
        }
        attack = Math.Clamp(attackSeconds, .005, 1);
        release = Math.Clamp(releaseSeconds, .01, 3);
    }

    public void Feed(float sample, int sampleRate, Preferences settings)
    {
        // Mono entry for programmatic sources. Device input uses AudioFormat.Process.
        if (sampleRate is < 8000 or > 384000) return;
        if (rate != sampleRate || envelope == 0) BeginBlock(sampleRate, settings.Attack, settings.Release);
        float x = float.IsFinite(sample) ? Math.Clamp(sample, -1, 1) : 0;
        Push(x, x * x, Math.Abs(x));
    }

    internal void Push(float mono, float squares, float magnitude)
    {
        ring[write] = mono;
        write = (write + 1) & (N - 1);
        if (available < N) available++;
        if (++hop >= Hop && available == N)
        {
            hop = 0;
            Spectrum();
        }
        power += squares;
        peak = Math.Max(peak, magnitude);
        if (++envelope < period) return;

        double dt = (double)envelope / rate;
        float rms = (float)Math.Sqrt(power / envelope);
        double instantaneous = Math.Log(1 + rms * 38) / Math.Log(39);
        energy = Smooth(energy, instantaneous, dt);
        lastBeat += dt;
        // Short envelope for transients, longer running reference for loud passages.
        if (rms > .012 && rms > baseline * 1.65 && rms > previousEnergy * 1.18 && lastBeat >= .19)
        {
            pulse = 1;
            lastBeat = 0;
        }
        else pulse *= (float)Math.Exp(-dt / .17);
        baseline += (rms - baseline) * (1 - Math.Exp(-dt / .28));
        previousEnergy = rms;
        lock (sync)
        {
            latest = new(bass, mid, high, pulse, peak, rms, energy, 1);
            received = Environment.TickCount64;
        }
        envelope = 0;
        power = peak = 0;
    }

    float Smooth(double old, double target, double delta)
        => (float)(old + (target - old) * (1 - Math.Exp(-delta / (target > old ? attack : release))));

    void Spectrum()
    {
        for (int i = 0; i < N; i++)
        {
            bins[i].X = ring[(write + i) & (N - 1)] * window[i];
            bins[i].Y = 0;
        }
        FastFourierTransform.FFT(true, 11, bins);
        double low = 0, body = 0, treble = 0;
        for (int i = 1; i < N / 2; i++)
        {
            double e = bins[i].X * bins[i].X + bins[i].Y * bins[i].Y;
            int f = i * rate / N;
            if (f < 220) low += e;
            else if (f < 3000) body += e;
            else treble += e;
        }
        double dt = (double)Hop / rate;
        bass = Smooth(bass, Math.Min(1, Math.Sqrt(low) * 10), dt);
        mid = Smooth(mid, Math.Min(1, Math.Sqrt(body) * 13), dt);
        high = Smooth(high, Math.Min(1, Math.Sqrt(treble) * 22), dt);
    }
}
