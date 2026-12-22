using System.Text.Json.Serialization;

namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainStandingResult(string Signal, double Room, IReadOnlyList<TrackSpanResult> Stands, IReadOnlyList<TrackSpanResult> Tail, [property: JsonPropertyName("vehicles")] IReadOnlyList<CarDocument> Cars);
