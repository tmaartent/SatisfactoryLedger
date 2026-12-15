namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailLayoutDocument(
    IReadOnlyList<TrackDocument> Tracks,
    IReadOnlyList<TrackJoinDocument> Joins,
    IReadOnlyList<SignalDocument>? Signals,
    IReadOnlyList<TrainStationDocument>? Stations,
    IReadOnlyList<BufferStopDocument>? BufferStops,
    IReadOnlyList<TrainDocument>? Trains);
