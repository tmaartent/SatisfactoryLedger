using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailsResult(
    int Version,
    bool HoldsRails,
    IReadOnlyList<TrackResult> Tracks,
    IReadOnlyList<SwitchResult> Switches,
    IReadOnlyList<TrainResult> Trains,
    RiskReportResult<TrainRiskKind, TrainRiskOrder, TrainRiskResult> TrainRisks,
    RiskReportResult<RailDesignRiskKind, RailDesignRiskOrder, RailDesignRiskResult> RailDesignRisks)
{
    public const int CurrentVersion = 4;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static RailsResult FromJson(string json) =>
        JsonSerializer.Deserialize<RailsResult>(json, SimulationJson.Options) ?? throw new JsonException("A rails result can't be empty");
}
