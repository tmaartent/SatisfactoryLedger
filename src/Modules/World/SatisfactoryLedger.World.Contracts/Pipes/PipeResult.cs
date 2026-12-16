using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeResult(
    int Version,
    IReadOnlyList<PipeDesignRiskDocument> Risks,
    IReadOnlyList<DesignRiskKindDocument> Kinds,
    IReadOnlyList<PipeHeadLiftDocument> HeadLifts)
{
    public const int CurrentVersion = 2;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static PipeResult FromJson(string json) =>
        JsonSerializer.Deserialize<PipeResult>(json, SimulationJson.Options) ?? throw new JsonException("A pipe result can't be empty");
}
