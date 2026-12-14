namespace WTBrOverlay.Core.Models;

public sealed class MapObject
{
    public long? Id { get; init; }
    public string Type { get; init; } = "";
    public string Icon { get; init; } = "";
    public string Color { get; init; } = "";
    public string Player { get; init; } = "";
    public string Actor { get; init; } = "";
    public double? PosX { get; init; }
    public double? PosY { get; init; }
    public double? Speed { get; init; }

    public string Team => Player.Trim().ToLowerInvariant();

    public bool IsPlayerUnit =>
        !string.IsNullOrWhiteSpace(Actor)
        && Team is "ally" or "enemy";
}
