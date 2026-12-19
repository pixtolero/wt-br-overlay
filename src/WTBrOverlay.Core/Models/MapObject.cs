using System.Globalization;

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
    /// Team derived from the player field, with a color fallback. Real
    /// clients report either named colors (blue/red) or hex values
    /// (#174DFF blue-ish ally, #fa0C00 red-ish enemy).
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

            var color = Color.Trim();
            if (color.StartsWith("#") && TryParseRgb(color, out var r, out var g, out var b))
            {
                if (g > r + 30 && g > b + 30)
                {
                    return "ally";
                }

                if (b > r + 30)
                {
                    return "ally";
                }

                if (r > b + 30)
                {
                    return "enemy";
                }

                return "unknown";
            }

            var named = color.ToLowerInvariant();
            if (named is "blue" or "green")
            {
                return "ally";
            }

            if (named is "red")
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

    /// <summary>
    /// Heuristic unit filter for clients that do not report actor names:
    /// team-colored objects with a real unit icon (airfields and markers
    /// have icon "none").
    /// </summary>
    public bool IsTeamUnit =>
        Team is "ally" or "enemy"
        && !string.IsNullOrWhiteSpace(Icon)
        && !string.Equals(Icon.Trim(), "none", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(Type.Trim(), "airfield", StringComparison.OrdinalIgnoreCase);

    private static bool TryParseRgb(string hex, out int r, out int g, out int b)
    {
        r = 0;
        g = 0;
        b = 0;
        var s = hex[1..];
        if (s.Length == 8)
        {
            s = s[2..];
        }

        if (s.Length != 6)
        {
            return false;
        }

        return int.TryParse(s[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r)
            && int.TryParse(s[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g)
            && int.TryParse(s[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b);
    }
}
