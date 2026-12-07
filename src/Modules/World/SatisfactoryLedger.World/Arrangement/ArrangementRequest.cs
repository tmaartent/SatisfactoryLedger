namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangementRequest(
    WorldRectangle? Area, double? PlotWidthMetres, double? PlotDepthMetres, double? RoadXMetres, double? RoadYMetres, IReadOnlyList<WorldRectangle>? Exclusions, int? Together, double? SpotWeight, double? CeilingMetres, bool? SupplyLines, int? Seconds, bool? Footprints = null);
