using WTBrOverlay.Core.Logging;
using WTBrOverlay.Core.Models;
using WTBrOverlay.Core.Settings;

namespace WTBrOverlay.Core.Api;

public sealed class WarThunderApiClient : IDisposable
{
    private readonly HttpClient _http;
    private int _lastState;

    public string BaseUrl { get; }

    public string? LastFailureReason { get; private set; }

    public WarThunderApiClient(string baseUrl = "http://127.0.0.1:8111")
    {
        BaseUrl = baseUrl.TrimEnd('/');
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromMilliseconds(800),
        };
    }

    /// <summary>
    /// Fetches /map_obj.json. Returns null when the game is not in a battle,
    /// is unreachable, or answers with something that is not a JSON array.
    /// State transitions are written to the log for diagnosis.
    /// </summary>
    public async Task<MapObjectSnapshot?> FetchAsync(CancellationToken ct = default)
    {
        string raw;
        try
        {
            using var resp = await _http.GetAsync(
                BaseUrl + "/map_obj.json", HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode)
            {
                OnFailure($"HTTP {(int)resp.StatusCode} ({resp.StatusCode})");
                return null;
            }

            raw = await resp.Content.ReadAsStringAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Cancellation requested by the caller is a control-flow signal,
            // not a network failure. Let the polling loop shut down promptly.
            throw;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException)
        {
            OnFailure($"{e.GetType().Name}: {Truncate(e.Message, 160)}");
            return null;
        }

        var trimmed = raw.TrimStart();
        if (trimmed.Length == 0 || trimmed[0] == '<')
        {
            OnFailure($"réponse non JSON: {Truncate(trimmed, 120)}");
            return null;
        }

        if (!MapObjectParser.TryParse(raw, out var objects))
        {
            Log.Error($"JSON de la carte non parsable: {Truncate(raw, 200)}");
            OnFailure("JSON non parsable");
            return null;
        }

        if (_lastState != 1)
        {
            Log.Info($"API OK ({objects.Count} objets, {objects.Count(o => o.IsPlayerUnit)} unités joueur)");
        }

        _lastState = 1;
        LastFailureReason = null;
        SaveRaw(raw);
        return new MapObjectSnapshot(objects, raw);
    }

    private void OnFailure(string reason)
    {
        LastFailureReason = reason;
        if (_lastState != -1)
        {
            Log.Info($"API injoignable — {reason}");
        }

        _lastState = -1;
    }

    private static void SaveRaw(string raw)
    {
        try
        {
            Directory.CreateDirectory(SettingsStore.SettingsDir);
            File.WriteAllText(Path.Combine(SettingsStore.SettingsDir, "last-map_obj.json"), raw);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string Truncate(string s, int n) => s.Length <= n ? s : s[..n];

    public void Dispose() => _http.Dispose();
}
