using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record ArrangementProblemDocument(
    IReadOnlyList<ArrangedFactoryDocument> Factories,
    IReadOnlyList<FixedPlaceDocument> Fixed,
    IReadOnlyList<ArrangementLinkDocument> Links,
    GridRectangleDocument Area,
    int GapX,
    int GapY,
    int Together,
    int Seconds,
    BeltFloorDocument? Floor = null,
    IReadOnlyList<SpotDocument>? Spots = null,
    IReadOnlyList<ItemSupplyDocument>? Supplies = null)
{
    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static ArrangementProblemDocument FromJson(string json) =>
        JsonSerializer.Deserialize<ArrangementProblemDocument>(json, SimulationJson.Options)
        ?? throw new JsonException("An arrangement problem document can't be empty");
}
