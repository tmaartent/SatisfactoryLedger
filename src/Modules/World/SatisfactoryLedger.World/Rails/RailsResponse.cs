namespace SatisfactoryLedger.World.Rails;

internal sealed record RailsResponse(bool HoldsRails, IReadOnlyList<TrackResponse> Tracks, IReadOnlyList<SignalResponse> Signals);
