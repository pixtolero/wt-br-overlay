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

    /// <summary>
    /// Team derived from the player field, with a color fallback, since the
    /// exact values reported by the game have been observed to vary.
    /// </summary>
    public string Team
    {
        get
        {
            var player = Player.Trim().ToLowerInvariant();
            if (player is "ally" or "allies" or "friendly" or "allie")
            {
                return "ally";
            }

            if (player is "enemy" or "enemies" or "hostile")
            {
                return "enemy";
            }

            var color = Color.Trim().ToLowerInvariant();
            if (color is "blue" or "green")
            {
                return "ally";
            }

            if (color is "red")
            {
                return "enemy";
            }

            return player.Length > 0 ? player : "unknown";
        }
    }

    /// <summary>
    /// Units controlled by a player carry an actor name; AI units do not.
    /// </summary>
    public bool IsPlayerUnit =>
        !string.IsNullOrWhiteSpace(Actor)
        && Team is "ally" or "enemy" or "unknown";
}
