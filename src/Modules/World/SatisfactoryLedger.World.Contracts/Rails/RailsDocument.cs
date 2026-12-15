using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailsDocument(int Version, RailLayoutDocument? Layout)
{
    public const int CurrentVersion = 1;

    public string ToJson() => JsonSerializer.Serialize(this, SimulationJson.Options);

    public static RailsDocument FromJson(string json)
    {
        RailsDocument document = JsonSerializer.Deserialize<RailsDocument>(json, SimulationJson.Options)
            ?? throw new JsonException("A rails document can't be empty");
        return document.Version == CurrentVersion
            ? document
            : throw new NotSupportedException($"Rails document version {document.Version} is not supported");
    }
}
