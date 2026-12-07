using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Analysis;

internal static class FactoryOutputs
{
    public static List<FactoryOutput> Of(FactoryHandovers handovers, IReadOnlyDictionary<Guid, string> names) =>
    [
        .. handovers.Outputs.Select(output => new FactoryOutput(
            output.Item.Id,
            SnapshotAnalysis.Round(output.Now),
            SnapshotAnalysis.Round(output.AtFullSpeed),
            SnapshotAnalysis.Round(output.ReceiversNeed),
            SnapshotAnalysis.Round(output.OthersBring),
            SnapshotAnalysis.Round(output.Short),
            SnapshotAnalysis.Round(output.Sunk),
            SnapshotAnalysis.Round(output.CannotLeave),
            [
                .. SnapshotAnalysis.Shown(output.Destinations, destination => destination.PerMinute)
                    .Select(shown => new OutputDestination(
                        shown.Value.Kind,
                        shown.Value.Owner,
                        shown.Value.Owner is { } owner ? names[owner] : null,
                        shown.Value.Building,
                        shown.PerMinute)),
            ])),
    ];
}
