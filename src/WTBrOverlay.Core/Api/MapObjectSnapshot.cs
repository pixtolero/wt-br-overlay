namespace WTBrOverlay.Core.Api;

public sealed record MapObjectSnapshot(IReadOnlyList<Models.MapObject> Objects, string RawJson);
