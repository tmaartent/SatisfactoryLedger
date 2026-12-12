namespace SatisfactoryLedger.World.Rails;

internal sealed record TrainStandingResponse(string Signal, double Room, IReadOnlyList<TrackSpanResponse> Stands, IReadOnlyList<TrackSpanResponse> Tail, IReadOnlyList<VehicleResponse> Vehicles);
