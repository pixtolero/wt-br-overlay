using WTBrOverlay.Core.Models;

namespace WTBrOverlay.Core.BattleRating;

public static class BattleSummaryCalculator
{
    public static BattleSummary Summarize(IReadOnlyList<MapObject> objects, BrResolver resolver)
    {
        var units = objects.Where(o => o.IsPlayerUnit).ToList();
        var unitMode = false;
        if (units.Count == 0)
        {
            units = objects.Where(o => o.IsTeamUnit).ToList();
            unitMode = units.Count > 0;
        }

        var best = new Dictionary<(string Team, string Actor), PlayerRating>();

        foreach (var o in units)
        {
            var estimate = resolver.ResolveFor(o);
            var actor = o.Actor.Trim();
            if (actor.Length == 0)
            {
                actor = o.Id is long id ? $"#{id}" : $"#{o.GetHashCode()}";
            }

            var key = (Team: o.Team, Actor: actor);
            if (!best.TryGetValue(key, out var prev) || IsBetter(estimate, prev.Estimate))
            {
                best[key] = new PlayerRating
                {
                    Actor = actor,
                    Team = key.Team,
                    UnitType = Describe(o),
                    Estimate = estimate,
                };
            }
        }

        var players = best.Values
            .OrderByDescending(p => p.Estimate.Typical ?? double.NegativeInfinity)
            .ToList();

        double? min = null;
        double? max = null;
        foreach (var v in players.Select(p => p.Estimate.Typical).OfType<double>())
        {
            if (min is null || v < min)
            {
                min = v;
            }

            if (max is null || v > max)
            {
                max = v;
            }
        }

        return new BattleSummary
        {
            HasData = players.Count > 0,
            Players = players,
            Enemy = TeamRange(players, "enemy"),
            Ally = TeamRange(players, "ally"),
            MinBr = min,
            MaxBr = max,
            UnknownCount = players.Count(p => !p.Estimate.IsKnown),
            UnitMode = unitMode,
        };
    }

    private static bool IsBetter(BrEstimate candidate, BrEstimate current) =>
        candidate.Typical is not null
        && (current.Typical is null || candidate.Typical > current.Typical);

    private static TeamSummary TeamRange(List<PlayerRating> players, string team)
    {
        var values = players
            .Where(p => p.Team == team && p.Estimate.Typical is not null)
            .Select(p => p.Estimate.Typical!.Value)
            .ToList();
        return new TeamSummary(
            team,
            values.Count == 0 ? null : values.Min(),
            values.Count == 0 ? null : values.Max(),
            players.Count(p => p.Team == team));
    }

    private static string Describe(MapObject o)
    {
        var type = o.Type?.Trim();
        if (!string.IsNullOrEmpty(type))
        {
            return type;
        }

        var icon = o.Icon?.Trim();
        return string.IsNullOrEmpty(icon) ? "inconnu" : icon;
    }
}
