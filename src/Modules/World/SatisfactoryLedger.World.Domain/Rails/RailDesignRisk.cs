using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailDesignRisk(
    RailDesignRiskKind Kind,
    RailRiskSite Site,
    BuildableId SitsAt,
    IReadOnlyList<BuildableId> Tracks,
    IReadOnlyList<BuildableId> SignalsInError,
    IReadOnlyList<DesignRiskNumber> Numbers,
    PointInMetres? Place,
    bool Unused) : IRisk<RailDesignRiskKind>
{
    public IReadOnlyList<string> Trains { get; init; } = [];

    public IReadOnlyList<BuildableId> Signals { get; init; } = [];

    public NearestStation? NearestStation { get; init; }

    internal static RailDesignRisk Found(
        RailDesignRiskKind kind,
        RailRiskSite site,
        BuildableId sitsAt,
        IReadOnlyList<BuildableId> tracks,
        PointInMetres? place,
        IReadOnlyList<DesignRiskNumber>? numbers = null,
        IReadOnlyList<BuildableId>? signalsInError = null) =>
        new(kind, site, sitsAt, tracks, signalsInError ?? [], numbers ?? [], place, Unused: false);
}
