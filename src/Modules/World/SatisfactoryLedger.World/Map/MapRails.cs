using SatisfactoryLedger.World.Rails;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapRails(
    IReadOnlyList<MapTrack> Tracks,
    IReadOnlyList<SignalResponse> Signals,
    IReadOnlyList<BufferStopResponse> BufferStops,
    IReadOnlyList<StationResponse> Stations);
