using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailsResponse(
    bool HoldsRails,
    IReadOnlyList<TrackResponse> Tracks,
    IReadOnlyList<SignalResponse> Signals,
    IReadOnlyList<StationResponse> Stations,
    IReadOnlyList<BufferStopResponse> BufferStops,
    IReadOnlyList<SwitchResponse> Switches,
    IReadOnlyList<TrainResponse> Trains,
    IReadOnlyList<RailRiskKindResponse<TrainRiskKind, TrainRiskOrder>> TrainRiskKinds,
    string? TrainRisksNotCheckedBecause);
