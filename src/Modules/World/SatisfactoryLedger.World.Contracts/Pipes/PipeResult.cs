using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeResult(
    int Version,
    RiskReportResult<DesignRiskKind, DesignRiskOrder, PipeDesignRiskDocument> DesignRisks,
    IReadOnlyList<PipeHeadLiftDocument> HeadLifts)
{
    public const int CurrentVersion = 4;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static PipeResult FromJson(string json) =>
        JsonSerializer.Deserialize<PipeResult>(json, SimulationJson.Options) ?? throw new JsonException("A pipe result can't be empty");
}
