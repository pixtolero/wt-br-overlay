using WTBrOverlay.Core.Api;
using WTBrOverlay.Core.Models;

namespace WTBrOverlay.Core.Api;

public sealed class WarThunderApiClient : IDisposable
{
    private readonly HttpClient _http;

    public string BaseUrl { get; }

    public WarThunderApiClient(string baseUrl = "http://localhost:8111")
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
                return null;
            }

            raw = await resp.Content.ReadAsStringAsync(ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException)
        {
            return null;
        }

        var trimmed = raw.TrimStart();
        if (trimmed.Length == 0 || trimmed[0] == '<')
        {
            return null;
        }

        if (!MapObjectParser.TryParse(raw, out var objects))
        {
            return null;
        }

        return new MapObjectSnapshot(objects, raw);
    }

    public void Dispose() => _http.Dispose();
}
