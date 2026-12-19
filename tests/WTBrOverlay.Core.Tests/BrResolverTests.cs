using WTBrOverlay.Core.BattleRating;
using WTBrOverlay.Core.Models;
using Xunit;

namespace WTBrOverlay.Core.Tests;

public class BrResolverTests
{
    private const string DbJson = """
    {
      "vehicles": { "ussr_t_34_85": { "br": 5.7, "name": "T-34-85" } },
      "classes": {
        "heavy tank": { "min": 1.0, "max": 10.7, "typical": 6.7 },
        "spaa": { "min": 1.0, "max": 12.0, "typical": 7.0 }
      }
    }
    """;

    private static BrDatabase Db() => BrDatabase.Parse(DbJson);

    [Fact]
    public void Resolves_vehicle_by_id()
    {
        var estimate = Db().ResolveVehicle("ussr_t_34_85");

        Assert.True(estimate.IsKnown);
        Assert.Equal(5.7, estimate.Typical);
        Assert.Equal(BrSource.Vehicle, estimate.Source);
        Assert.Equal("T-34-85", estimate.Label);
    }

    [Fact]
    public void Resolves_class_case_insensitively()
    {
        var estimate = Db().Resolve("Heavy Tank ", "");

        Assert.True(estimate.IsKnown);
        Assert.Equal(6.7, estimate.Typical);
        Assert.Equal(BrSource.Class, estimate.Source);
    }

    [Fact]
    public void Resolves_spaa_normalized()
    {
        var estimate = Db().Resolve("SPAA", "");

        Assert.True(estimate.IsKnown);
        Assert.Equal(7.0, estimate.Typical);
    }

    [Fact]
    public void Resolves_partial_class_names()
    {
        var estimate = Db().Resolve("heavy tank (captured)", "");

        Assert.True(estimate.IsKnown);
        Assert.Equal(6.7, estimate.Typical);
    }

    [Fact]
    public void Resolves_class_from_camelcase_icon()
    {
        var estimate = Db().Resolve("ground_model", "HeavyTank");

        Assert.True(estimate.IsKnown);
        Assert.Equal(6.7, estimate.Typical);
    }

    [Fact]
    public void Unknown_unit_yields_unknown_estimate()
    {
        var estimate = Db().Resolve("hovercraft", "");

        Assert.False(estimate.IsKnown);
        Assert.Equal(BrSource.Unknown, estimate.Source);
    }

    [Fact]
    public void Actor_vehicle_takes_precedence_over_class()
    {
        var actors = new Dictionary<string, string> { ["Toto"] = "ussr_t_34_85" };
        var resolver = new BrResolver(Db(), actors);
        var obj = new MapObject { Actor = "Toto", Player = "enemy", Type = "medium tank" };

        var estimate = resolver.ResolveFor(obj);

        Assert.Equal(BrSource.Vehicle, estimate.Source);
        Assert.Equal(5.7, estimate.Typical);
    }

    [Fact]
    public void Unknown_actor_vehicle_falls_back_to_class()
    {
        var actors = new Dictionary<string, string> { ["Toto"] = "ussr_not_in_db" };
        var resolver = new BrResolver(Db(), actors);
        var obj = new MapObject { Actor = "Toto", Player = "enemy", Type = "SPAA" };

        var estimate = resolver.ResolveFor(obj);

        Assert.Equal(BrSource.Class, estimate.Source);
        Assert.Equal(7.0, estimate.Typical);
    }

    [Fact]
    public void Resolve_uses_icon_when_type_missing()
    {
        var estimate = Db().Resolve("", "icon:heavy_0");

        Assert.False(estimate.IsKnown);
    }
}
