using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DronesDocument(int Version, DroneLayoutDocument? Layout)
{
    public const int CurrentVersion = 3;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static DronesDocument FromJson(string json)
    {
        DronesDocument document = JsonSerializer.Deserialize<DronesDocument>(json, SimulationJson.Options)
            ?? throw new JsonException("A drones document can't be empty");
        return document.Version == CurrentVersion
            ? document
            : throw new NotSupportedException($"Drones document version {document.Version} is not supported");
    }
}
