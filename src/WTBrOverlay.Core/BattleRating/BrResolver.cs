using WTBrOverlay.Core.Models;

namespace WTBrOverlay.Core.BattleRating;

/// <summary>
/// Resolves the battle rating of a unit. When the game log gave us the exact
/// vehicle of a player this session, the vehicle table wins; otherwise we
/// fall back to the unit class reported by the map API.
/// </summary>
public sealed class BrResolver
{
    private static readonly IDictionary<string, string> NoActorVehicles =
        new Dictionary<string, string>();

    private readonly BrDatabase _db;
    private readonly IDictionary<string, string> _actorVehicles;

    public BrResolver(BrDatabase db, IDictionary<string, string>? actorVehicles = null)
    {
        _db = db;
        _actorVehicles = actorVehicles ?? NoActorVehicles;
    }

    public BrEstimate ResolveFor(MapObject obj)
    {
        if (!string.IsNullOrWhiteSpace(obj.Actor)
            && _actorVehicles.TryGetValue(obj.Actor.Trim(), out var vehicle))
        {
            var viaVehicle = _db.ResolveVehicle(vehicle);
            if (viaVehicle.IsKnown)
            {
                return viaVehicle;
            }
        }

        return _db.Resolve(obj.Type, obj.Icon);
    }
}
