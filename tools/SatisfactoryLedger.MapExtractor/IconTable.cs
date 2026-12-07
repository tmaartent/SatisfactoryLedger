using System.Text.Json;

namespace SatisfactoryLedger.MapExtractor;

internal sealed record IconTable(int Version, string GameVersion, IReadOnlyList<IconEntry> Icons)
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IconTable Build(string gameVersion, IEnumerable<GameIcon> icons) =>
        new(CurrentVersion, gameVersion, [.. icons.OrderBy(icon => icon.ClassName, StringComparer.Ordinal).Select(icon => new IconEntry(icon.ClassName, "image/png", icon.Png))]);

    public string ToJson() => JsonSerializer.Serialize(this, Json);
}
