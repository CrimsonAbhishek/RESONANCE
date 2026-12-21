using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;

static class ProviderRules
{
    public static string Metadata(string key) => typeof(ProviderRules).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == key)?.Value?.Trim() ?? "";

    public static string Application => $"RESONANCE/{typeof(ProviderRules).Assembly.GetName().Version.ToString(3)}";
    public static bool Identified(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 512 &&
        value.All(c => c >= 33 && c <= 126 && c != '(' && c != ')' && c != '\\');

    public static HttpClient Client(int limit, int timeoutSeconds = 9) => new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        MaxResponseHeadersLength = 32
    })
    { Timeout = TimeSpan.FromSeconds(timeoutSeconds), MaxResponseContentBufferSize = limit };

    // User permission is separate. Avoid storing even the in-memory result if
    // an HTTP directive would require revalidation or an explicit expiry.
    internal static bool MayCache(HttpResponseMessage response)
    {
        var headers = response.Headers;
        if (headers.Contains("Cache-Control") && headers.CacheControl == null) return false;
        var control = headers.CacheControl;
        return control?.NoStore != true && control?.NoCache != true && control?.MustRevalidate != true &&
            control?.MaxAge == null && control?.SharedMaxAge == null && !response.Content.Headers.Contains("Expires") &&
            !headers.Pragma.Any(p => p.Name.Equals("no-cache", StringComparison.OrdinalIgnoreCase)) &&
            !headers.Vary.Contains("*");
    }

    public static string Canon(string s)
    {
        if (string.IsNullOrWhiteSpace(s) || s.Length > 2048) return "";
        try
        {
            var result = new StringBuilder(s.Length);
            string normalized = s.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
            foreach (var rune in normalized.EnumerateRunes())
                if (Rune.IsLetterOrDigit(rune) || Rune.GetUnicodeCategory(rune) is
                    System.Globalization.UnicodeCategory.NonSpacingMark or
                    System.Globalization.UnicodeCategory.SpacingCombiningMark or
                    System.Globalization.UnicodeCategory.EnclosingMark)
                    result.Append(rune.ToString());
            return result.ToString();
        }
        catch (ArgumentException) { return ""; }
    }

    static readonly Regex Connectors = new(@"\s*(?:[,;&]|\s+(?:ft\.?|feat\.?|featuring|and|with|x|\+)\s+)\s*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    public static bool Artists(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || a.Length > 1024 || b.Length > 1024) return false;
        string[] left = Connectors.Split(a).Select(Canon).ToArray();
        string[] right = Connectors.Split(b).Select(Canon).ToArray();
        return left.Length <= 20 && left.All(name => name.Length > 0) && left.SequenceEqual(right);
    }

    public static bool SameLength(double a, double b) =>
        double.IsFinite(a) && double.IsFinite(b) && (a <= 0 ? b <= 0 : b > 0 && Math.Abs(a - b) <= .35);
}

// One shared lane per external service. Injected transports use separate lanes so
// a simulated Retry-After cannot affect an actual provider.
sealed class RequestLane
{
    readonly SemaphoreSlim gate = new(1);
    readonly TimeSpan spacing;
    DateTimeOffset next;
    public RequestLane(double gapSeconds) => spacing = TimeSpan.FromSeconds(gapSeconds);
    public TimeSpan Remaining => next - DateTimeOffset.UtcNow;
    public async Task<HttpResponseMessage> Send(HttpClient client, HttpRequestMessage request, CancellationToken token)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        bool attempted = false;
        try
        {
            TimeSpan wait = Remaining;
            if (wait.TotalSeconds > 4) return new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests);
            if (wait > TimeSpan.Zero) await Task.Delay(wait, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            attempted = true;
            var response = await client.SendAsync(request, token).ConfigureAwait(false);
            if ((int)response.StatusCode is 429 or 503)
            {
                var retry = response.Headers.RetryAfter;
                var now = DateTimeOffset.UtcNow;
                double seconds = (retry?.Delta ?? (retry?.Date - now) ?? TimeSpan.FromMinutes(1)).TotalSeconds;
                seconds = Math.Max(1, seconds);
                double extra = Random.Shared.NextDouble() * Math.Min(2, seconds * .25);
                next = seconds >= (DateTimeOffset.MaxValue - now).TotalSeconds - 3
                    ? DateTimeOffset.MaxValue : now.AddSeconds(seconds + extra);
            }
            return response;
        }
        finally
        {
            if (attempted)
            {
                var floor = DateTimeOffset.UtcNow + spacing;
                if (next < floor) next = floor;
            }
            gate.Release();
        }
    }
}
