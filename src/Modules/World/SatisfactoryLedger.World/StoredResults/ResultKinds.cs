using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.StoredResults;

internal static class ResultKinds
{
    public static IReadOnlyList<ResultKind> All { get; } = Enum.GetValues<ResultKind>();

    public static int CurrentVersion(this ResultKind kind) => kind switch
    {
        ResultKind.Analysis => AnalysisDocument.CurrentVersion,
        ResultKind.Rails => RailsResult.CurrentVersion,
        ResultKind.Pipes => PipeResult.CurrentVersion,
        ResultKind.Vehicles => VehiclePathsResult.CurrentVersion,
        ResultKind.Drones => DronesResult.CurrentVersion,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A result kind without a version"),
    };
}
