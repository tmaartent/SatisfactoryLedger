using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record ArrangementProposalDocument(
    IReadOnlyDictionary<string, GridRectangleDocument> Places,
    double Cost,
    double CostNow,
    ArrangementQuality Quality,
    TimeSpan Duration,
    IReadOnlyList<RoutedBeltDocument>? Belts = null,
    IReadOnlyList<ArrangementLinkDocument>? Unrouted = null,
    int Placements = 1,
    string? NotFoundReason = null)
{
    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static ArrangementProposalDocument FromJson(string json) =>
        JsonSerializer.Deserialize<ArrangementProposalDocument>(json, SimulationJson.Options)
        ?? throw new JsonException("An arrangement proposal document can't be empty");
}
