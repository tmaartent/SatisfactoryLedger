using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record NearestStationResponse(string Name, double Metres)
{
    public static NearestStationResponse? From(NearestStationDocument? station) => station is { } nearest ? new(nearest.Name, nearest.Metres) : null;
}
