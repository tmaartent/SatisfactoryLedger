using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailDesignRiskResponse(
    RailDesignRiskKind Kind,
    RailRiskSite Site,
    string SitsAt,
    IReadOnlyList<string> Tracks,
    IReadOnlyList<string> SignalsInError,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    bool Unused,
    IReadOnlyList<string> Trains,
    IReadOnlyList<string> Signals,
    NearestStationResponse? NearestStation);
