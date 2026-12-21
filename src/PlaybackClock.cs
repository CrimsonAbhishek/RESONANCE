// One clock per selected session. UTC corrects a fresh publisher sample only once.
// The intervals between polls use a monotonic clock so system time changes cannot move a lyric.
internal sealed class PlaybackClock
{
    bool initialized, running;
    double previousRaw, previousOrigin, previousPosition, previousRate, sampledAt;
    long previousStamp;

    public void Reset() => initialized = false;

    public double Observe(double origin, double end, double absolute, long stamp, double age,
        double rate, bool play, double now, bool trackChanged = false)
    {
        double duration = Math.Max(0, end - origin);
        double raw = Math.Max(0, absolute - origin);
        bool sameEpoch = initialized && !trackChanged && previousOrigin == origin;
        bool sameStamp = initialized && previousStamp == stamp;
        double value;
        if (sameEpoch && sameStamp && previousRaw == raw)
        {
            // A publisher may toggle playback or change its rate without republishing
            // the timeline. Freeze at pause, resume from there, keep continuity across rate changes.
            value = Advance(previousPosition, now - sampledAt, previousRate, running, duration);
        }
        else
        {
            // A changed raw sample with a reused timestamp represents a new anchor (seek,
            // new track, stale publisher). Never apply the previous song's age.
            double correction = double.IsFinite(age) && age >= 0 && !sameStamp ? age : 0;
            if (duration == 0 && correction > 2 ||
                duration > 0 && raw + correction * rate > duration + .25 ||
                initialized && correction > Math.Max(2, now - sampledAt + 1))
                correction = 0;
            value = Advance(raw, correction, rate, play, duration);
        }

        initialized = true;
        previousRaw = raw; previousOrigin = origin; previousStamp = stamp;
        previousPosition = value; sampledAt = now;
        running = play; previousRate = rate;
        return value;
    }

    public static double Advance(double pos, double age, double rate, bool play, double duration)
    {
        double delta = play && double.IsFinite(age) && rate is > 0 and <= 8 ? Math.Max(0, age) * rate : 0;
        double elapsed = double.IsFinite(pos) ? Math.Max(0, pos + delta) : 0;
        return duration > 0 ? Math.Min(elapsed, duration) : elapsed;
    }
}
