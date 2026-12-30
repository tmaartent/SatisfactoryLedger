using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Persistence;

internal sealed class StoredSnapshot
{
    public required Guid Id { get; init; }

    public required string SessionName { get; init; }

    public required int GameBuild { get; init; }

    public required DateTimeOffset SavedAt { get; init; }

    public required DateTimeOffset ImportedAt { get; init; }

    public required SnapshotCounts Counts { get; init; }

    public required List<string> UnknownRecipes { get; init; }

    public required List<UnsupportedDocument> Unsupported { get; init; }

    public required string Content { get; init; }

    public string? Foundations { get; init; }
}