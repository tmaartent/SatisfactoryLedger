namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailsResult(
    int Version,
    bool HoldsRails,
    IReadOnlyList<TrackResult> Tracks,
    IReadOnlyList<SignalResult> Signals,
    IReadOnlyList<StationResult> Stations,
    IReadOnlyList<BufferStopResult> BufferStops,
    IReadOnlyList<SwitchResult> Switches,
    IReadOnlyList<TrainResult> Trains,
    IReadOnlyList<TrainRiskNotChecked> TrainRisksNotChecked,
    IReadOnlyList<RailDesignRiskResult> RailDesignRisks,
    IReadOnlyList<RailDesignRiskNotChecked> RailDesignRisksNotChecked)
{
    public const int CurrentVersion = 1;
}
