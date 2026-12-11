namespace SatisfactoryLedger.World.Rails;

internal sealed record TrainStandingResponse(string Signal, double Room, IReadOnlyList<RouteStretchResponse> Stands, IReadOnlyList<RouteStretchResponse> Tail);
