using NAudio.Wave;

public partial class Player
{
    async Task PlaybackChecks()
    {
        // Real coordination classes, deterministic fake session work. No user session commands.
        var pending = new PlaybackPoll();
        using var commands = new PlaybackCommands();
        var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool stale = false;
        var request = pending.Run(async cancel =>
        {
            await blocked.Task;
            cancel.ThrowIfCancellationRequested();
            stale = true;
        }, () => throw new Exception("Unexpected poll fault"));
        var sent = new List<string>();
        var success = await commands.Run(_ => { sent.Add("play"); return Task.FromResult(""); });
        Check("transport proceeds during pending metadata", pending.Busy && success == "" && sent.Count == 1);
        var first = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var a = commands.Run(_ => { sent.Add("next"); return first.Task; });
        var b = commands.Run(_ => { sent.Add("prev"); return Task.FromResult(""); });
        Check("second command waits for first", !b.IsCompleted && sent.Count == 2);
        first.SetResult("");
        await Task.WhenAll(a, b);
        Check("rapid transport dispatch in order", string.Join(",", sent) == "play,next,prev");

        var source = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = commands.Run(_ => source.Task);
        var old = commands.Run(_ => { sent.Add("old"); return Task.FromResult(""); });
        commands.Dispose();
        source.TrySetResult("");
        Check("source switch rejects queued commands", await active != "" && await old != "" && !sent.Contains("old"));
        pending.Invalidate();
        bool refreshed = false;
        await pending.Run(_ => { refreshed = true; return Task.CompletedTask; }, () => throw new Exception());
        blocked.SetResult();
        await request;
        Check("late metadata suppressed across lifecycle boundary", refreshed && !stale && !pending.Busy);
        using (var inactive = new Media())
        {
            inactive.Dispose();
            Check("shutdown rejects further transport", (await inactive.Send("next")).Length > 0);
        }

        var catalog = new PlaybackCatalog<object>();
        var left = new object();
        var right = new object();
        catalog.Update([left, right], _ => "browser.exe");
        string l = catalog.Entries[0].Id, r = catalog.Entries[1].Id;
        catalog.Update([right, left], _ => "browser.exe");
        Check("duplicate app labels and stable live-object selection",
            l != r && catalog.Name(l, false) != catalog.Name(r, false) &&
            catalog.Find(l).Session == left && catalog.Find(r).Session == right && Media.PersistentSource(l) == "browser.exe");
        catalog.Update([right, new object()], _ => "browser.exe");
        Check("closed duplicate cannot select replacement by ordinal", catalog.Find(l) == null);

        var timeline = new PlaybackClock();
        double At(double raw, long stamp, double age, bool playing, double time, double rate = 1, bool changed = false)
            => timeline.Observe(10, 130, raw, stamp, age, rate, playing, time, changed);
        Check("fresh publisher age, nonzero start", At(30, 3, 2, true, 0) == 22);
        Check("wall-clock jump cannot shift playback", At(30, 3, 9000, true, 1) == 23);
        Check("freeze and resume an unchanged source sample",
            At(30, 3, 4, false, 2) == 24 && At(30, 3, 9, false, 7) == 24 && At(30, 3, 13, true, 11) == 24);
        Check("rate changes do not rescale earlier time",
            At(30, 3, 14, true, 12, 2) == 25 && At(30, 3, 15, true, 13, 2) == 27);
        Check("forward seek with reused plausible timestamp", At(75, 3, 16, true, 14) == 65);
        Check("backward seek with fresh timestamp", At(20, 8, .5, true, 15) == 10.5);
        Check("identical metadata and repeated timeline can restart", At(20, 8, 1.5, true, 16, changed: true) == 10);
        Check("stale but plausible timestamp after discontinuity", At(25, 9, 50, true, 17) == 15);
        timeline.Reset();
        Check("unknown duration preserves nonnegative elapsed", timeline.Observe(11, 0, 15, 1, 0, 1, true, 0) == 4 &&
            timeline.Observe(11, 0, 15, 1, 180, 1, true, 3) == 7);

        static float Sample(WaveFormat format, byte[] bytes)
        {
            if (!AudioFormat.TryRead(format, out var reader)) throw new Exception("Expected supported format");
            return reader.Sample(bytes);
        }
        Check("integer PCM unsigned 8 and signed 16, 24, 32",
            Sample(new WaveFormat(44100, 8, 1), [128]) == 0 &&
            Sample(new WaveFormat(44100, 16, 2), [0, 64]) == .5f &&
            Sample(new WaveFormat(48000, 24, 2), [0, 0, 192]) == -.5f &&
            Sample(new WaveFormat(96000, 32, 6), [0, 0, 0, 64]) == .5f);
        Check("extensible and IEEE float format handling",
            Sample(new WaveFormatExtensible(48000, 24, 6), [0, 0, 64]) == .5f &&
            Sample(new WaveFormatExtensible(48000, 32, 2), BitConverter.GetBytes(-.5f)) == -.5f &&
            Sample(WaveFormat.CreateIeeeFloatWaveFormat(44100, 1), BitConverter.GetBytes(float.NaN)) == 0 &&
            Sample(WaveFormat.CreateIeeeFloatWaveFormat(44100, 1), BitConverter.GetBytes(float.PositiveInfinity)) == 0);
        Check("unsupported and malformed sample formats rejected",
            !AudioFormat.TryRead(new WaveFormat(48000, 20, 2), out _) &&
            !AudioFormat.TryRead(new WaveFormat(1000, 16, 2), out _) &&
            !AudioFormat.TryRead(WaveFormat.CreateMuLawFormat(8000, 1), out _));

        AudioFormat.TryRead(new WaveFormat(48000, 16, 2), out var pcm);
        var opposite = new byte[240 * 4];
        for (int i = 0; i < opposite.Length; i += 4) { opposite[i + 1] = 64; opposite[i + 3] = 192; }
        var meter = new Analyzer();
        pcm.Process(opposite, meter, .02, .1);
        var levels = meter.Snapshot;
        Check("5 ms envelope and onset before first FFT, opposite channels",
            levels.Rms == .5f && levels.Peak == .5f && levels.Pulse > .99f && levels.Energy > 0 && levels.Bass == 0);
        pcm.Process(new byte[48000 * 4], meter, .02, .1);
        Check("silence decays envelope and transient", meter.Energy < .001 && meter.Pulse < .01 && meter.Rms == 0);
        pcm.Process(opposite, meter, .02, .1);
        Check("fresh onset after silence", meter.Pulse > .99f);
        var settings = new Preferences { Attack = .035, Release = .15 };
        foreach (int hz in new[] { 94, 790, 6500 })
        {
            var fft = new Analyzer();
            for (int i = 0; i < 44100; i++) fft.Feed((float)Math.Sin(i * Math.Tau * hz / 44100) * .4f, 44100, settings);
            var signal = fft.Snapshot;
            Check($"overlapped 44.1 kHz FFT at {hz} Hz", hz switch
            {
                94 => signal.Bass > .85 && signal.Mid < .1 && signal.High < .1,
                790 => signal.Mid > .85 && signal.Bass < .1 && signal.High < .1,
                _ => signal.High > .85 && signal.Bass < .1 && signal.Mid < .1
            });
        }
        Check("invalid media image rejected", Media.DecodeImage([0, 1, 2], 300) == null &&
            Media.DecodeImage([255, 216, 255, 1, 0, 3, 4, 5, 6, 7, 8, 9], 300) == null);
    }
}
