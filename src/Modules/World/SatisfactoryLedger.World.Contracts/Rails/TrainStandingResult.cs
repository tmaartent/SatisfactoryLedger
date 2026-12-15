namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainStandingResult(string Signal, double Room, IReadOnlyList<TrackSpanResult> Stands, IReadOnlyList<TrackSpanResult> Tail, IReadOnlyList<VehicleDocument> Vehicles);
