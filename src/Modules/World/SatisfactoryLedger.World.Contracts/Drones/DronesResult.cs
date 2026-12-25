using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DronesResult(int Version, bool HoldsDrones, IReadOnlyList<DroneResult> Drones, IReadOnlyList<DronePortResult> Ports)
{
    public const int CurrentVersion = 1;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static DronesResult FromJson(string json) =>
        JsonSerializer.Deserialize<DronesResult>(json, SimulationJson.Options) ?? throw new JsonException("A drones result can't be empty");
}
