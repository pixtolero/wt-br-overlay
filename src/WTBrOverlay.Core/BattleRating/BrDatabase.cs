using System.Text.Json;
using System.Text.RegularExpressions;
using WTBrOverlay.Core.Models;

namespace WTBrOverlay.Core.BattleRating;

public sealed class BrClassEntry
{
    public double Min { get; init; }
    public double Max { get; init; }
    public double Typical { get; init; }
}

public sealed class BrVehicleEntry
{
    public double Br { get; init; }
    public string Name { get; init; } = "";
}

/// <summary>
/// Local database mapping unit classes (as reported by /map_obj.json) and
/// vehicle ids (as reported by game.log) to battle ratings.
/// </summary>
public sealed class BrDatabase
{
    public IReadOnlyDictionary<string, BrVehicleEntry> Vehicles { get; init; } =
        new Dictionary<string, BrVehicleEntry>();

    public IReadOnlyDictionary<string, BrClassEntry> Classes { get; init; } =
        new Dictionary<string, BrClassEntry>();

    public static BrDatabase LoadFromFile(string path) => Parse(File.ReadAllText(path));

    public static BrDatabase Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var vehicles = new Dictionary<string, BrVehicleEntry>(StringComparer.OrdinalIgnoreCase);
        var classes = new Dictionary<string, BrClassEntry>(StringComparer.OrdinalIgnoreCase);

        if (root.TryGetProperty("vehicles", out var vehiclesEl) && vehiclesEl.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in vehiclesEl.EnumerateObject())
            {
                if (p.Value.ValueKind != JsonValueKind.Object || !p.Value.TryGetProperty("br", out var brEl) || !brEl.TryGetDouble(out var br))
                {
                    continue;
                }

                vehicles[Normalize(p.Name)] = new BrVehicleEntry
                {
                    Br = br,
                    Name = p.Value.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String
                        ? nameEl.GetString() ?? ""
                        : "",
                };
            }
        }

        if (root.TryGetProperty("classes", out var classesEl) && classesEl.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in classesEl.EnumerateObject())
            {
                if (p.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var min = GetDouble(p.Value, "min", 0);
                var max = GetDouble(p.Value, "max", min);
                var typical = GetDouble(p.Value, "typical", (min + max) / 2);
                if (typical <= 0)
                {
                    typical = (min + max) / 2;
                }

                classes[Normalize(p.Name)] = new BrClassEntry { Min = min, Max = max, Typical = typical };
            }
        }

        return new BrDatabase { Vehicles = vehicles, Classes = classes };
    }

    public BrEstimate ResolveVehicle(string vehicleId)
    {
        if (Vehicles.TryGetValue(Normalize(vehicleId), out var v))
        {
            return new BrEstimate(v.Br, v.Br, v.Br, BrSource.Vehicle, v.Name);
        }

        return BrEstimate.Unknown;
    }

    public BrEstimate Resolve(string unitType, string icon)
    {
        var viaType = ResolveVehicle(unitType);
        if (viaType.IsKnown)
        {
            return viaType;
        }

        var viaIcon = ResolveVehicle(icon);
        if (viaIcon.IsKnown)
        {
            return viaIcon;
        }

        var key = Normalize(unitType);
        if (key.Length == 0)
        {
            key = Normalize(icon);
        }

        var viaClass = LookupClass(key, unitType);
        if (viaClass.IsKnown)
        {
            return viaClass;
        }

        var iconKey = Normalize(icon);
        if (iconKey.Length > 0 && iconKey != key)
        {
            viaClass = LookupClass(iconKey, unitType);
            if (viaClass.IsKnown)
            {
                return viaClass;
            }
        }

        return BrEstimate.Unknown;
    }

    private BrEstimate LookupClass(string key, string label)
    {
        if (key.Length == 0)
        {
            return BrEstimate.Unknown;
        }

        if (Classes.TryGetValue(key, out var exact))
        {
            return FromClass(exact, label);
        }

        var partial = Classes
            .Where(kv => kv.Key.Length >= 3 && key.Contains(kv.Key))
            .OrderByDescending(kv => kv.Key.Length)
            .FirstOrDefault();
        return partial.Key is not null ? FromClass(partial.Value, label) : BrEstimate.Unknown;
    }

    private static BrEstimate FromClass(BrClassEntry c, string label) =>
        new(c.Typical, c.Min, c.Max, BrSource.Class, label);

    internal static string Normalize(string s)
    {
        var trimmed = (s ?? "").Trim();
        if (trimmed.StartsWith("icon:", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[5..];
        }

        trimmed = Regex.Replace(trimmed, "(?<=[a-z0-9])(?=[A-Z])", " ");
        return trimmed.ToLowerInvariant().Replace('_', ' ').Trim();
    }

    private static double GetDouble(JsonElement el, string name, double fallback) =>
        el.TryGetProperty(name, out var v) && v.TryGetDouble(out var d) ? d : fallback;
}
