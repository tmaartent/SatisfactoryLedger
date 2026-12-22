using System.Text.Json.Serialization;

namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainResult(
    string Id,
    string Name,
    double Length,
    bool TwoHeaded,
    [property: JsonPropertyName("vehicles")] IReadOnlyList<CarDocument> Cars,
    IReadOnlyList<StopResult?> Stops,
    IReadOnlyList<LegResult> Legs,
    IReadOnlyList<UnpredictableLegResult> UnpredictableLegs,
    IReadOnlyList<int> RiskIndexes,
    int RiskCount);
