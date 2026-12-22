using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathsResult(int Version, bool HoldsVehiclePaths, IReadOnlyList<VehicleResult> Vehicles)
{
    public const int CurrentVersion = 1;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static VehiclePathsResult FromJson(string json) =>
        JsonSerializer.Deserialize<VehiclePathsResult>(json, SimulationJson.Options) ?? throw new JsonException("A vehicle paths result can't be empty");
}
