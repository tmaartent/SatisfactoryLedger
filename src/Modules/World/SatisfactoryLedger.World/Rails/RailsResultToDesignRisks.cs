using SatisfactoryLedger.World.DesignRisks;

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
                    .. rails.RailDesignRisks.Risks.Select(risk => new RailDesignRiskResponse(
                        risk.Kind,
                        risk.Site,
                        risk.SitsAt,
                        risk.Tracks,
                        risk.SignalsInError,
                        DesignRiskPosition.From(risk.Position),
                        [.. risk.Numbers.Select(DesignRiskNumber.From)],
                        risk.Unused,
                        risk.Trains,
                        risk.Signals,
                        NearestStationResponse.From(risk.NearestStation))),
                ],
                [.. rails.RailDesignRisks.Kinds.Select(kind => kind.ToResponse())],
                rails.RailDesignRisks.NotCheckedBecause);
        }
    }
}
