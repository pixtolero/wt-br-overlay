using WTBrOverlay.Core.Api;
using WTBrOverlay.Core.BattleRating;
using WTBrOverlay.Core.GameLog;
using WTBrOverlay.Core.Logging;
using WTBrOverlay.Core.Models;
using WTBrOverlay.Core.Settings;

namespace WTBrOverlay.App.Services;

public sealed class BattlePoller : IDisposable
{
    private readonly WarThunderApiClient _api;
    private readonly OverlaySettings _settings;
    private readonly GameLogWatcher? _logWatcher;
    private readonly Dictionary<string, string> _actorVehicles = new(StringComparer.OrdinalIgnoreCase);
    private readonly BrResolver _resolver;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _loop;
    private DateTime _lastSuccessUtc;
    private string? _lastRawJson;
    private bool _lastHasData;
    private int _lastPlayerCount = -1;

    public event Action<BattleSummary>? Updated;

    public BattleSummary Latest { get; private set; } = BattleSummary.Empty;
    public string? LastRawJson => _lastRawJson;
    public IReadOnlyList<string> GameLogSamples => _logWatcher?.RecentLines ?? new List<string>();

    public BattlePoller(BrDatabase db, OverlaySettings settings, string? gameLogPath)
    {
        _settings = settings;
        _api = new WarThunderApiClient(settings.ApiBaseUrl);
        _resolver = new BrResolver(db, _actorVehicles);

        if (settings.EnableGameLog && gameLogPath is not null)
        {
            IEnumerable<string> patterns = settings.GameLogPatterns is { Count: > 0 }
                ? settings.GameLogPatterns
                : GameLogWatcher.DefaultPatterns;
            _logWatcher = new GameLogWatcher(gameLogPath, patterns);
            _logWatcher.VehicleResolved += (actor, vehicle) => _actorVehicles[actor] = vehicle;
        }

        _loop = Task.Run(() => RunAsync(_cts.Token));
        Log.Info($"Poller démarré (api={_api.BaseUrl}, intervalle={_settings.PollIntervalMs} ms, gameLog={gameLogPath ?? "non trouvé"})");
    }

    private async Task RunAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(Math.Max(250, _settings.PollIntervalMs)));
        while (await timer.WaitForNextTickAsync(ct))
        {
            _logWatcher?.Poll();

            MapObjectSnapshot? snapshot = null;
            try
            {
                snapshot = await _api.FetchAsync(ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Log.Error("Erreur inattendue lors de la récupération des données", e);
            }

            if (snapshot is not null)
            {
                _lastRawJson = snapshot.RawJson;
                _lastSuccessUtc = DateTime.UtcNow;
                var summary = BattleSummaryCalculator.Summarize(snapshot.Objects, _resolver);
                if (!summary.HasData)
                {
                    var combos = snapshot.Objects
                        .GroupBy(o => $"{o.Player}|{o.Color}|{o.Type}|{o.Icon}|{(string.IsNullOrWhiteSpace(o.Actor) ? "-" : o.Actor)}")
                        .Select(g => Truncate($"{g.Key}×{g.Count()}", 70))
                        .ToList();
                    summary.StatusDetail = Truncate(
                        $"0 joueur · {string.Join(" · ", combos.Take(3))}", 220);
                    LogReceivedCombinations(snapshot.Objects);
                }

                if (summary.HasData != _lastHasData || summary.Players.Count != _lastPlayerCount)
                {
                    Log.Info(summary.HasData
                        ? $"Bataille : {summary.Players.Count} joueurs, {summary.UnknownCount} BR inconnus"
                        : "Aucune unité joueur dans les données de la carte");
                    _lastHasData = summary.HasData;
                    _lastPlayerCount = summary.Players.Count;
                }

                Latest = summary;
                Updated?.Invoke(summary);
            }
            else if (Latest.HasData && (DateTime.UtcNow - _lastSuccessUtc).TotalSeconds > 5)
            {
                Latest = new BattleSummary
                {
                    StatusDetail = $"Jeu injoignable — {_api.LastFailureReason ?? "raison inconnue"}",
                };
                _lastHasData = false;
                _lastPlayerCount = -1;
                Updated?.Invoke(Latest);
            }
        }
    }

    private string? _lastComboSignature;

    private void LogReceivedCombinations(IReadOnlyList<MapObject> objects)
    {
        var signature = string.Join(" | ", objects
            .GroupBy(o => $"{o.Player}/{o.Color}/{o.Type}/{o.Icon}/{(string.IsNullOrWhiteSpace(o.Actor) ? "sans-pseudo" : "pseudo:" + o.Actor)}")
            .Select(g => $"{g.Key}×{g.Count()}")
            .OrderBy(s => s, StringComparer.Ordinal));
        if (signature == _lastComboSignature)
        {
            return;
        }

        _lastComboSignature = signature;
        Log.Info("Combinaisons reçues : " + signature);
    }

    private static string Truncate(string s, int n) => s.Length <= n ? s : s[..n];

    public void Dispose()
    {
        _cts.Cancel();
        try
        {
            _loop.Wait(1000);
        }
        catch (Exception)
        {
        }

        _cts.Dispose();
        _api.Dispose();
        _logWatcher?.Dispose();
    }
}
