using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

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
    RailRiskReportResult<TrainRiskKind, TrainRiskOrder, TrainRiskResult> TrainRisks,
    RailRiskReportResult<RailDesignRiskKind, RailDesignRiskOrder, RailDesignRiskResult> RailDesignRisks)
{
    public const int CurrentVersion = 2;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static RailsResult FromJson(string json) =>
        JsonSerializer.Deserialize<RailsResult>(json, SimulationJson.Options) ?? throw new JsonException("A rails result can't be empty");
}
