namespace WTBrOverlay.Core.Models;

public sealed class PlayerRating
{
    public required string Actor { get; init; }
    public required string Team { get; init; }
    public required string UnitType { get; init; }
    public required BrEstimate Estimate { get; init; }
}
