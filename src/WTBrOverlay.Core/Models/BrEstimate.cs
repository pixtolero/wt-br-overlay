namespace WTBrOverlay.Core.Models;

public enum BrSource
{
    Vehicle,
    Class,
    Unknown,
}

public sealed record BrEstimate(double? Typical, double Min, double Max, BrSource Source, string Label)
{
    public static readonly BrEstimate Unknown = new(null, double.NaN, double.NaN, BrSource.Unknown, "?");

    public bool IsKnown => Source != BrSource.Unknown;
}
