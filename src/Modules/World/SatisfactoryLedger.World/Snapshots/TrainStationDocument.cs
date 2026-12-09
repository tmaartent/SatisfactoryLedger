namespace SatisfactoryLedger.World.Snapshots;

internal sealed record TrainStationDocument(
    string Id,
    string Name,
    string? Identifier,
    string Track,
    PositionDocument Facing,
    IReadOnlyList<PlatformDocument> Platforms);
