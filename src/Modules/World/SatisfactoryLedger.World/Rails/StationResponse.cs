namespace SatisfactoryLedger.World.Rails;

internal sealed record StationResponse(string Id, string Name, TrackPosition From, TrackPosition To, IReadOnlyList<PlatformResponse> Platforms, RailBuildingResponse? Building);
