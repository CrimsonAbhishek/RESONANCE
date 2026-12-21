using System.Threading;

// Dispatcher-owned. Commands can proceed during a metadata fetch, but never overtake
// another command. Each source has its own lane. A retired lane never receives a replacement.
internal sealed class PlaybackCommands : IDisposable
{
    readonly CancellationTokenSource lifetime = new();
    Task tail = Task.CompletedTask;
    int count;
    bool retired;
    const string Changed = "Playback source changed. Try again.";

    public async Task<string> Run(Func<CancellationToken, Task<string>> dispatch)
    {
        if (retired) return Changed;
        if (count >= 12) return "The player is still handling earlier commands.";
        count++;
        var previous = tail;
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var token = lifetime.Token;
        tail = done.Task;
        try
        {
            await previous.WaitAsync(token);
            token.ThrowIfCancellationRequested();
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(3));
            var result = await dispatch(limit.Token).WaitAsync(limit.Token);
            return token.IsCancellationRequested ? Changed : result;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return Changed; }
        catch (OperationCanceledException) { Diagnostic.Event("media.command.timeout"); return "The player did not respond in time."; }
        catch (Exception ex) { Diagnostic.Event("media.command", ex); return "Playback control failed. Check the selected source."; }
        finally { count--; done.TrySetResult(); }
    }

    public void Dispose()
    {
        if (retired) return;
        retired = true;
        lifetime.Cancel();
        lifetime.Dispose();
    }
}

// A cancellable generation makes late manager, metadata and thumbnail completions harmless.
// Invalidation frees the dispatcher to poll the next source without waiting for an old WinRT call.
internal sealed class PlaybackPoll
{
    CancellationTokenSource active;
    public bool Busy => active != null;
    public void Invalidate()
    {
        var old = active;
        active = null;
        old?.Cancel();
    }

    public async Task Run(Func<CancellationToken, Task> read, Action fail)
    {
        if (Busy) return;
        using var current = new CancellationTokenSource();
        active = current;
        try { await read(current.Token); }
        catch (Exception) when (current.IsCancellationRequested) { }
        catch (Exception ex) { Diagnostic.Event("media.poll", ex); fail(); }
        finally { if (active == current) active = null; }
    }
}

// Windows supplies an app ID and a live session object, not a stable ID per tab.
// Distinguish simultaneous publishers only while their native objects remain alive.
internal sealed class PlaybackCatalog<T> where T : class
{
    internal sealed class Entry(T session, string app, int number)
    {
        public readonly T Session = session;
        public readonly string App = app;
        public readonly int Number = number;
        public string Id = app;
        public string Title;
        public bool Multiple;
    }

    const char Separator = '\u001f';
    int last;
    public Entry[] Entries { get; private set; } = [];
    public static string Persistent(string id) => (id ?? "").Split(Separator)[0];
    public void Clear() => Entries = [];
    public void Update(IEnumerable<T> sessions, Func<T, string> appIdentity)
    {
        var old = Entries;
        var fresh = new List<Entry>();
        foreach (var session in sessions)
        {
            string app = appIdentity(session);
            var item = Array.Find(old, e => e.Session.Equals(session) && e.App == app);
            fresh.Add(item ?? new Entry(session, app, ++last));
        }
        foreach (var entry in fresh)
        {
            entry.Multiple = fresh.Any(e => e != entry && e.App == entry.App);
            if (entry.Multiple) entry.Id = entry.App + Separator + entry.Number;
        }
        Entries = fresh.ToArray();
    }

    public Entry Find(string id) => Array.Find(Entries, item => item.Id == id);

    public string Name(string id, bool detailed)
    {
        if (string.IsNullOrEmpty(id)) return "Automatic";
        var entry = Find(id);
        var app = Persistent(id).Split('!')[0].Replace(".exe", "", StringComparison.OrdinalIgnoreCase);
        if (entry?.Multiple != true) return app;
        string label = app + " · " + entry.Number;
        return detailed && !string.IsNullOrEmpty(entry.Title) ? label + "  /  " + entry.Title : label;
    }
}
