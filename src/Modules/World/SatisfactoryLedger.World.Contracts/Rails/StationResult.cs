namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record StationResult(string Id, string Name, PointResult From, PointResult To, IReadOnlyList<PlatformResult> Platforms, RailBuildingResult? Building = null);
