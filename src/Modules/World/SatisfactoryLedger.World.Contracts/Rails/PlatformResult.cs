namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record PlatformResult(string Id, PlatformKind Kind, PointResult From, PointResult To, bool TurnedRound, RailBuildingResult? Building = null);
