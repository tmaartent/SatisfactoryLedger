using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record PlatformShape(string Id, PlatformKind Kind, PointResult From, PointResult To, bool TurnedRound, RailBuildingShape? Building = null);
