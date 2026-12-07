using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Analysis;

internal static class FactoryInputs
{
    public static List<FactoryInput> Of(FactoryHandovers handovers, IReadOnlyDictionary<Guid, string> names) =>
    [
        .. handovers.Inputs.Select(input => new FactoryInput(
            input.Item.Id,
            SnapshotAnalysis.Round(input.Arriving),
            SnapshotAnalysis.Round(input.Need),
            SnapshotAnalysis.Round(input.Short()),
            [
                .. SnapshotAnalysis.Shown(input.Sources, source => source.PerMinute)
                    .Select(shown => new InputSource(
                        shown.Value.Kind,
                        shown.Value.Owner,
                        shown.Value.Owner is { } owner ? names[owner] : null,
                        shown.Value.Building,
                        shown.Value.Id?.Id,
                        shown.PerMinute)),
            ])),
    ];
}
