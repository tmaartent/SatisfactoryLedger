using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathsDocument(int Version, VehiclePathLayoutDocument? Layout)
{
    public const int CurrentVersion = 1;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static VehiclePathsDocument FromJson(string json)
    {
        VehiclePathsDocument document = JsonSerializer.Deserialize<VehiclePathsDocument>(json, SimulationJson.Options)
            ?? throw new JsonException("A vehicle paths document can't be empty");
        return document.Version == CurrentVersion
            ? document
            : throw new NotSupportedException($"Vehicle paths document version {document.Version} is not supported");
    }
}
