using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathsResult(
    int Version,
    bool HoldsVehiclePaths,
    IReadOnlyList<VehicleResult> Vehicles,
    RiskReportResult<VehiclePathDesignRiskKind, VehiclePathDesignRiskOrder, VehiclePathDesignRiskResult> DesignRisks,
    RiskReportResult<VehicleRiskKind, VehicleRiskOrder, VehicleRiskResult> VehicleRisks,
    IReadOnlyList<FuelNeedResult> FuelNeeds,
    string? FuelNeedsNotKnownBecause,
    bool FlowAnalysisPending)
{
    public const int CurrentVersion = 10;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static VehiclePathsResult FromJson(string json) =>
        JsonSerializer.Deserialize<VehiclePathsResult>(json, SimulationJson.Options) ?? throw new JsonException("A vehicle paths result can't be empty");
}
