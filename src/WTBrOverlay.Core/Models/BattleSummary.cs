namespace WTBrOverlay.Core.Models;

public sealed record TeamSummary(string Team, double? MinBr, double? MaxBr, int PlayerCount);

public sealed class BattleSummary
{
    public bool HasData { get; init; }
    public IReadOnlyList<PlayerRating> Players { get; init; } = [];
    public TeamSummary Enemy { get; init; } = new("enemy", null, null, 0);
    public TeamSummary Ally { get; init; } = new("ally", null, null, 0);
    public double? MinBr { get; init; }
    public double? MaxBr { get; init; }
    public int UnknownCount { get; init; }

    /// <summary>Human-readable reason when there is no data to show.</summary>
    public string StatusDetail { get; set; } = "";

    /// <summary>True when the client does not report actor names and BRs are computed per unit.</summary>
    public bool UnitMode { get; init; }

    public static BattleSummary Empty { get; } = new();
}
