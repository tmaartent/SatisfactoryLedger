using System.Text.Json;

namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record AnalysisDocument(
    int Version,
    IReadOnlyList<MachineStateDocument> Machines,
    IReadOnlyList<BottleneckDocument> Bottlenecks,
    IReadOnlyList<UnusedSupplyDocument> UnusedSupply,
    IReadOnlyList<UnknownSupplyDocument> UnknownSupply,
    IReadOnlyList<UnsettledPartDocument> UnsettledParts,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Into,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> CouldBring)
{
    public const int CurrentVersion = 17;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static AnalysisDocument FromJson(string json) =>
        JsonSerializer.Deserialize<AnalysisDocument>(json, SimulationJson.Options) ?? throw new JsonException("An analysis document can't be empty");

    public HashSet<string> Approximate() => [.. UnsettledParts.SelectMany(part => part.Buildables)];
}