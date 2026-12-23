using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailsResponse(
    bool HoldsRails,
    IReadOnlyList<TrackResponse> Tracks,
    IReadOnlyList<SwitchResponse> Switches,
    IReadOnlyList<TrainResponse> Trains,
    IReadOnlyList<RiskKindResponse<TrainRiskKind, TrainRiskOrder>> TrainRiskKinds,
    string? TrainRisksNotCheckedBecause);
