using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Persistence;
namespace SatisfactoryLedger.World.Snapshots;

internal sealed record SnapshotResponse(
    Guid Id,
    string SessionName,
    int GameBuild,
    DateTimeOffset SavedAt,
    DateTimeOffset ImportedAt,
    SnapshotCounts Counts,
    IReadOnlyList<string> UnknownRecipes,
    IReadOnlyList<UnsupportedResponse> Unsupported,
    AnalysisStatus Analysis)
{
    public static SnapshotResponse From(StoredSnapshot snapshot, AnalysisStatus analysis) => new(
        snapshot.Id, snapshot.SessionName, snapshot.GameBuild, snapshot.SavedAt, snapshot.ImportedAt, snapshot.Counts,
        snapshot.UnknownRecipes,
        [.. snapshot.Unsupported.Select(unsupported => new UnsupportedResponse(unsupported.ClassName, unsupported.Count))],
        analysis);
}