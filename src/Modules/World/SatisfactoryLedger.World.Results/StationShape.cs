using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record StationShape(string Id, string Name, PointResult From, PointResult To, IReadOnlyList<PlatformShape> Platforms, RailBuildingShape? Building = null);
