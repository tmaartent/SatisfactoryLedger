using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Results;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal static class RailsResultToDesignRisks
{
    extension(RailDesignRisksResponse)
    {
        public static RailDesignRisksResponse From(Wire.RailsResult rails)
        {
            ArgumentNullException.ThrowIfNull(rails);
            return new RailDesignRisksResponse(
                [
                    .. rails.RailDesignRisks.Select(risk => new RailDesignRiskResponse(
                        risk.Kind.As<RailDesignRiskKind>(),
                        risk.Site.As<RailRiskSite>(),
                        risk.SitsAt,
                        risk.Tracks,
                        risk.SignalsInError,
                        RailsResultToResponse.DesignRiskPositionOf(risk.Position),
                        [.. risk.Numbers.Select(DesignRiskNumber.From)],
                        risk.Unused,
                        risk.Trains,
                        risk.Signals)),
                ],
                [
                    .. RailDesignRiskKinds.Ranking.InOrder.Select(kind =>
                    {
                        RailRiskKindRow<RailDesignRiskOrder> row = RailDesignRiskKinds.Of(kind);
                        string? notCheckedBecause = rails.RailDesignRisksNotChecked.FirstOrDefault(entry => entry.Kind.As<RailDesignRiskKind>() == kind)?.Because;
                        return new RailDesignRiskKindResponse(
                            kind,
                            row.Title,
                            row.Summary,
                            row.Source,
                            row.SourceUrl.AbsoluteUri,
                            row.Order,
                            rails.RailDesignRisks.Count(risk => risk.Kind.As<RailDesignRiskKind>() == kind),
                            notCheckedBecause is null,
                            notCheckedBecause);
                    }),
                ]);
        }
    }
}
