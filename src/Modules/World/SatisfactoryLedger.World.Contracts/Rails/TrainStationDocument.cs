namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainStationDocument(string Id, string Name, string? Identifier, string Track, PositionDocument Facing, IReadOnlyList<PlatformDocument> Platforms, string? ClassName = null);
