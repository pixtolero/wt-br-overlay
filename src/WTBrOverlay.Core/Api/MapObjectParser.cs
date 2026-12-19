using System.Text.Json;
using WTBrOverlay.Core.Models;

namespace WTBrOverlay.Core.Api;

public static class MapObjectParser
{
    public static bool TryParse(string json, out IReadOnlyList<MapObject> objects)
    {
        objects = [];
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            // The local map API contract is a JSON array. A different valid
            // JSON root (object, string, number, etc.) is an invalid response,
            // not a successful empty map.
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            objects = Parse(doc.RootElement);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public static IReadOnlyList<MapObject> Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<MapObject>();
        foreach (var el in root.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var (posX, posY) = GetPosition(el);
            result.Add(new MapObject
            {
                Id = GetId(el),
                Type = GetString(el, "type"),
                Icon = GetString(el, "icon"),
                Color = GetString(el, "color"),
                Player = GetString(el, "player"),
                Actor = GetString(el, "actor"),
                Speed = GetNumber(el, "speed"),
                PosX = posX,
                PosY = posY,
            });
        }

        return result;
    }

    private static long? GetId(JsonElement el) =>
        el.TryGetProperty("id", out var id) ? AsLong(id) : null;

    private static string GetString(JsonElement el, string name) =>
        el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? ""
            : "";

    private static double? GetNumber(JsonElement el, string name) =>
        el.TryGetProperty(name, out var v) ? AsDouble(v) : null;

    private static (double? X, double? Y) GetPosition(JsonElement el)
    {
        if (!el.TryGetProperty("position", out var pos))
        {
            return (null, null);
        }

        if (pos.ValueKind == JsonValueKind.Array)
        {
            double? x = null;
            double? y = null;
            var i = 0;
            foreach (var v in pos.EnumerateArray())
            {
                if (i == 0)
                {
                    x = AsDouble(v);
                }
                else if (i == 1)
                {
                    y = AsDouble(v);
                    break;
                }

                i++;
            }

            return (x, y);
        }

        if (pos.ValueKind == JsonValueKind.Object)
        {
            return (GetNumber(pos, "x"), GetNumber(pos, "y"));
        }

        return (null, null);
    }

    private static long? AsLong(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var l))
        {
            return l;
        }

        if (v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static double? AsDouble(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d))
        {
            return d;
        }

        if (v.ValueKind == JsonValueKind.String
            && double.TryParse(v.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return null;
    }
}
