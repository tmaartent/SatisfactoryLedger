using SatisfactoryLedger.World.Analysis;

namespace SatisfactoryLedger.World.Factories;

internal sealed record FactoryPreview(
    IReadOnlyList<string> Logistics,
    IReadOnlyList<ConnectionSummary> Outputs,
    IReadOnlyList<ConnectionSummary> Inputs,
    IReadOnlyList<PreviewItem> Leaving,
    IReadOnlyList<PreviewItem> Arriving,
    IReadOnlyList<string> Connected,
    IReadOnlyList<string> Supplies,
    FactoryPower? Power = null);
