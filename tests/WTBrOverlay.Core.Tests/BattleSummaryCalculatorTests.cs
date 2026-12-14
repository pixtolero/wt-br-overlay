using WTBrOverlay.Core.BattleRating;
using WTBrOverlay.Core.Models;
using Xunit;

namespace WTBrOverlay.Core.Tests;

public class BattleSummaryCalculatorTests
{
    private const string DbJson = """
    {
      "classes": {
        "medium tank": { "min": 1.0, "max": 11.7, "typical": 6.3 },
        "light tank": { "min": 1.0, "max": 9.3, "typical": 4.7 },
        "heavy tank": { "min": 1.0, "max": 10.7, "typical": 6.7 }
      }
    }
    """;

    private static BrResolver Resolver() =>
        new(BrDatabase.Parse(DbJson));

    [Fact]
    public void Computes_min_max_overall_and_per_team()
    {
        var summary = BattleSummaryCalculator.Summarize(new[]
        {
            Obj("A", "enemy", "medium tank"),
            Obj("B", "enemy", "light tank"),
            Obj("C", "ally", "heavy tank"),
            Obj("D", "ally", "light tank"),
        }, Resolver());

        Assert.True(summary.HasData);
        Assert.Equal(4.7, summary.MinBr);
        Assert.Equal(6.7, summary.MaxBr);
        Assert.Equal(5.7, summary.Ally.MinBr);
        Assert.Equal(6.7, summary.Ally.MaxBr);
        Assert.Equal(4.7, summary.Enemy.MinBr);
        Assert.Equal(6.3, summary.Enemy.MaxBr);
        Assert.Equal(2, summary.Ally.PlayerCount);
        Assert.Equal(2, summary.Enemy.PlayerCount);
        Assert.Equal(0, summary.UnknownCount);
    }

    [Fact]
    public void Deduplicates_actors_keeping_highest_estimate()
    {
        var summary = BattleSummaryCalculator.Summarize(new[]
        {
            Obj("A", "enemy", "medium tank"),
            Obj("A", "enemy", "light tank"),
        }, Resolver());

        Assert.Equal(1, summary.Players.Count);
        Assert.Equal(6.3, summary.Enemy.MaxBr);
        Assert.Equal(6.3, summary.Enemy.MinBr);
    }

    [Fact]
    public void Ignores_ai_units_and_neutrals()
    {
        var summary = BattleSummaryCalculator.Summarize(new[]
        {
            Obj("A", "enemy", "medium tank"),
            new MapObject { Player = "enemy", Type = "medium tank" },
            Obj("AI", "ally", "heavy tank", isNeutral: true),
        }, Resolver());

        Assert.Equal(1, summary.Players.Count);
        Assert.Equal(0, summary.Ally.PlayerCount);
    }

    [Fact]
    public void Counts_unknown_br()
    {
        var summary = BattleSummaryCalculator.Summarize(new[]
        {
            Obj("A", "enemy", "hovercraft"),
            Obj("B", "ally", "medium tank"),
        }, Resolver());

        Assert.Equal(1, summary.UnknownCount);
        Assert.Equal(6.3, summary.MinBr);
        Assert.Equal(6.3, summary.MaxBr);
    }

    [Fact]
    public void Empty_input_has_no_data()
    {
        var summary = BattleSummaryCalculator.Summarize([], Resolver());

        Assert.False(summary.HasData);
        Assert.Null(summary.MinBr);
        Assert.Null(summary.MaxBr);
    }

    private static MapObject Obj(string actor, string team, string type, bool isNeutral = false) =>
        new()
        {
            Actor = actor,
            Player = isNeutral ? "neutral" : team,
            Type = type,
        };
}
