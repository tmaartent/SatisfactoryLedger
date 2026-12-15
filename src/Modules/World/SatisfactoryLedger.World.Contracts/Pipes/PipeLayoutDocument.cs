using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeLayoutDocument(
    int Version,
    IReadOnlyList<PipePartDocument> Parts,
    IReadOnlyList<PipeLinkDocument> Links,
    IReadOnlyList<PipeNetworkDocument> Networks,
    IReadOnlyList<PipeEndDocument> Ends,
    IReadOnlyList<PipeBuildingDocument> Buildings,
    KnownPipeFacts Known,
    IReadOnlyList<PipePieceDocument> Heights,
    IReadOnlyList<FluidOutputDocument> Outputs,
    IReadOnlyList<PipeEndHeightDocument> EndHeights)
{
    public const int CurrentVersion = 1;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static PipeLayoutDocument FromJson(string json)
    {
        PipeLayoutDocument document = JsonSerializer.Deserialize<PipeLayoutDocument>(json, SimulationJson.Options)
            ?? throw new JsonException("A pipe layout document can't be empty");
        return document.Version == CurrentVersion
            ? document
            : throw new NotSupportedException($"Pipe layout document version {document.Version} is not supported");
    }
}
