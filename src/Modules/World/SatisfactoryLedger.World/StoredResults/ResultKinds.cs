using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.StoredResults;

internal static class ResultKinds
{
    public static IReadOnlyList<ResultKind> All { get; } = Enum.GetValues<ResultKind>();

    public static int CurrentVersion(this ResultKind kind) => kind switch
    {
        ResultKind.Rails => RailsResult.CurrentVersion,
        ResultKind.Pipes => PipeResult.CurrentVersion,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A result kind without a version"),
    };
}
