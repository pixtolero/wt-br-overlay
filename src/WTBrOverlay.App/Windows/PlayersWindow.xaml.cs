using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using WTBrOverlay.App.ViewModels;
using WTBrOverlay.Core.Models;

namespace WTBrOverlay.App.Windows;

public partial class PlayersWindow : Window
{
    public ObservableCollection<PlayerRow> Rows { get; } = new();

    public PlayersWindow()
    {
        InitializeComponent();
        DataContext = this;
    }

    public void Update(BattleSummary s)
    {
        Rows.Clear();
        if (!s.HasData)
        {
            return;
        }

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
}
