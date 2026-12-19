using WTBrOverlay.Core.Models;
using Xunit;

namespace WTBrOverlay.Core.Tests;

public class MapObjectTests
{
    [Theory]
    [InlineData("ally", "", "ally")]
    [InlineData("allies", "", "ally")]
    [InlineData("enemy", "", "enemy")]
    [InlineData("enemies", "", "enemy")]
    [InlineData("", "blue", "ally")]
    [InlineData("", "green", "ally")]
    [InlineData("", "red", "enemy")]
    [InlineData("", "#fa0C00", "enemy")]
    [InlineData("", "#174DFF", "ally")]
    [InlineData("", "#00FF00", "ally")]
    [InlineData("", "#AAFF0000", "enemy")]
    [InlineData("neutral", "", "neutral")]
    [InlineData("", "", "unknown")]
    public void Team_is_resolved_from_player_then_color(string player, string color, string expected)
    {
        var obj = new MapObject { Player = player, Color = color };

        Assert.Equal(expected, obj.Team);
    }

    [Fact]
    public void Actor_units_without_explicit_team_are_still_players()
    {
        var obj = new MapObject { Actor = "Toto", Player = "", Color = "" };

        Assert.True(obj.IsPlayerUnit);
        Assert.Equal("unknown", obj.Team);
    }

    [Fact]
    public void Units_without_actor_are_never_players()
    {
        var obj = new MapObject { Player = "enemy", Color = "red" };

        Assert.False(obj.IsPlayerUnit);
    }

    [Fact]
    public void Neutral_units_with_actor_are_not_players()
    {
        var obj = new MapObject { Actor = "AI", Player = "neutral" };

        Assert.False(obj.IsPlayerUnit);
    }
}
