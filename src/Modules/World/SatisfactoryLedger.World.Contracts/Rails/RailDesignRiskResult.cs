using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailDesignRiskResult(
    RailDesignRiskKind Kind,
    RailRiskSite Site,
    string SitsAt,
    IReadOnlyList<string> Tracks,
    IReadOnlyList<string> SignalsInError,
    PointResult? Position,
    IReadOnlyList<DesignRiskNumberDocument> Numbers,
    bool Unused,
    IReadOnlyList<string> Trains,
    IReadOnlyList<string> Signals,
    NearestStationDocument? NearestStation);
