using System.Collections.ObjectModel;
using System.Globalization;
using WTBrOverlay.Core.Models;

namespace WTBrOverlay.App.ViewModels;

public sealed class BattleMonitorViewModel : ViewModelBase
{
    private string _overallText = "—";
    private string _enemyLine = "Ennemis —";
    private string _allyLine = "Alliés —";
    private string _statusLine = "En attente d'une bataille…";

    public string OverallText { get => _overallText; set => Set(ref _overallText, value); }
    public string EnemyLine { get => _enemyLine; set => Set(ref _enemyLine, value); }
    public string AllyLine { get => _allyLine; set => Set(ref _allyLine, value); }
    public string StatusLine { get => _statusLine; set => Set(ref _statusLine, value); }

    public ObservableCollection<PlayerRow> Rows { get; } = new();

    public void Update(BattleSummary s)
    {
        Rows.Clear();
        if (!s.HasData)
        {
            OverallText = "—";
            EnemyLine = "Ennemis —";
            AllyLine = "Alliés —";
            StatusLine = string.IsNullOrWhiteSpace(s.StatusDetail)
                ? "En attente d'une bataille…"
                : s.StatusDetail;
            return;
        }

        OverallText = $"BR {Fmt(s.MinBr)} – {Fmt(s.MaxBr)}";
        EnemyLine = $"Ennemis  {Fmt(s.Enemy.MinBr)} – {Fmt(s.Enemy.MaxBr)}  ({s.Enemy.PlayerCount})";
        AllyLine = $"Alliés  {Fmt(s.Ally.MinBr)} – {Fmt(s.Ally.MaxBr)}  ({s.Ally.PlayerCount})";

        var noun = s.UnitMode ? "unité" : "joueur";
        var parts = new List<string> { $"{s.Players.Count} {noun}{(s.Players.Count > 1 ? "s" : "")}" };
        if (s.UnitMode)
        {
            parts.Add("pseudos indisponibles");
        }

        if (s.UnknownCount > 0)
        {
            parts.Add($"{s.UnknownCount} BR inconnu{(s.UnknownCount > 1 ? "s" : "")}");
        }

        parts.Add("BR estimés");
        StatusLine = string.Join(" · ", parts);

        foreach (var p in s.Players)
        {
            Rows.Add(new PlayerRow(
                Br: p.Estimate.Typical is null
                    ? "?"
                    : p.Estimate.Typical.Value.ToString("0.0", CultureInfo.InvariantCulture),
                Actor: p.Actor,
                Team: p.Team,
                Unit: Describe(p)));
        }
    }

    private static string Describe(PlayerRating p) => p.Estimate.Source switch
    {
        BrSource.Vehicle => string.IsNullOrEmpty(p.Estimate.Label) ? p.UnitType : p.Estimate.Label,
        BrSource.Class => $"{p.UnitType} (classe)",
        _ => $"{p.UnitType} ?",
    };

    private static string Fmt(double? v) =>
        v is null ? "—" : v.Value.ToString("0.0", CultureInfo.InvariantCulture);
}
