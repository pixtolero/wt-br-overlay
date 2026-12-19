using WTBrOverlay.Core.Api;
using Xunit;

namespace WTBrOverlay.Core.Tests;

public class MapObjectParserTests
{
    private const string SampleJson = """
    [
      {
        "id": 302541262,
        "type": "heavy tank",
        "icon": "icon:heavy_0",
        "blink": false,
        "color": "blue",
        "damage": 0,
        "player": "ally",
        "position": [100.5, 200.25],
        "speed": 3.4,
        "actor": "Toto"
      },
      {
        "id": 123,
        "type": "medium tank",
        "player": "enemy",
        "position": {"x": 1.0, "y": 2.0}
      },
      {
        "id": 456,
        "type": "airfield",
        "player": "neutral"
      }
    ]
    """;

    [Fact]
    public void Parses_player_units_with_fields()
    {
        var objects = MapObjectParser.Parse(System.Text.Json.JsonDocument.Parse(SampleJson).RootElement);

        Assert.Equal(3, objects.Count);

        var first = objects[0];
        Assert.Equal("Toto", first.Actor);
        Assert.Equal("ally", first.Team);
        Assert.Equal("heavy tank", first.Type);
        Assert.Equal("icon:heavy_0", first.Icon);
        Assert.Equal(100.5, first.PosX);
        Assert.Equal(200.25, first.PosY);
        Assert.Equal(3.4, first.Speed);
        Assert.True(first.IsPlayerUnit);

        var second = objects[1];
        Assert.Equal(1.0, second.PosX);
        Assert.Equal(2.0, second.PosY);
        Assert.Equal("enemy", second.Team);

        Assert.False(objects[2].IsPlayerUnit);
    }

    [Fact]
    public void Units_without_actor_are_not_player_units()
    {
        var objects = MapObjectParser.Parse(System.Text.Json.JsonDocument.Parse(SampleJson).RootElement);

        Assert.Equal(1, objects.Count(o => o.IsPlayerUnit));
    }

    [Fact]
    public void TryParse_rejects_invalid_json()
    {
        var ok = MapObjectParser.TryParse("not json at all <", out var objects);

        Assert.False(ok);
        Assert.Empty(objects);
    }

    [Theory]
    [InlineData("{\"status\":\"unavailable\"}")]
    [InlineData("\"unavailable\"")]
    [InlineData("123")]
    [InlineData("null")]
    public void TryParse_rejects_valid_json_with_non_array_root(string json)
    {
        var ok = MapObjectParser.TryParse(json, out var objects);

        Assert.False(ok);
        Assert.Empty(objects);
    }

    [Fact]
    public void TryParse_accepts_empty_array()
    {
        var ok = MapObjectParser.TryParse("[]", out var objects);

        Assert.True(ok);
        Assert.Empty(objects);
    }

    [Fact]
    public void TryParse_accepts_array_with_objects()
    {
        var ok = MapObjectParser.TryParse(SampleJson, out var objects);

        Assert.True(ok);
        Assert.Equal(3, objects.Count);
    }
}
