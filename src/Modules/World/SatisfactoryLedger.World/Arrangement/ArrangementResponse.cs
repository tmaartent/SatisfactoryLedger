using SatisfactoryLedger.World.Contracts.Arrangement;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangementResponse(
    ArrangementSummary Summary,
    IReadOnlyList<ArrangedFactoryResponse> Factories,
    IReadOnlyList<FixedPlaceResponse> Fixed,
    IReadOnlyList<ArrangementLinkDocument> Links,
    IReadOnlyList<RoutedBeltResponse> Belts,
    IReadOnlyList<ArrangementLinkDocument> Unrouted,
    IReadOnlyList<ExistingWayResponse> Ways);
