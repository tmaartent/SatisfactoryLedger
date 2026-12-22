using System.Text.Json.Serialization;

namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainDocument(string Id, string Name, [property: JsonPropertyName("vehicles")] IReadOnlyList<CarDocument> Cars, IReadOnlyList<string> Timetable);
