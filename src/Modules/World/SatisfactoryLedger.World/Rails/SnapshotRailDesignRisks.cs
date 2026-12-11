using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Rails;

internal static class SnapshotRailDesignRisks
{
    private const int DecimalsOfACentimetre = 2;

    public static RailDesignRisksResponse For(SnapshotDocument snapshot)
    {
        RailDesignRiskReport report = snapshot.Rails is { } rails
            ? RailDesignRisks.Find(SnapshotRails.LayoutOf(rails))
            : RailDesignRiskReport.WithoutRails;
        return new RailDesignRisksResponse(
            [
                .. report.Risks.Select(risk => new RailDesignRiskResponse(
                    risk.Kind,
                    risk.Site,
                    risk.SitsAt.Id,
                    [.. risk.Tracks.Select(track => track.Id)],
                    [.. risk.SignalsInError.Select(signal => signal.Id)],
                    PositionOf(risk.Place),
                    [.. risk.Numbers.Select(SnapshotDesignRisks.NumberOf)],
                    risk.Unused,
                    risk.Trains,
                    [.. risk.Signals.Select(signal => signal.Id)])),
            ],
            [
                .. RailDesignRiskKinds.InOrder.Select(kind =>
                {
                    RailDesignRiskKindRow row = RailDesignRiskKinds.Of(kind);
                    string? notCheckedBecause = report.NotChecked.GetValueOrDefault(kind);
                    return new RailDesignRiskKindResponse(
                        kind,
                        row.Title,
                        row.Summary,
                        row.Source,
                        row.SourceUrl.AbsoluteUri,
                        row.Order,
                        report.Risks.Count(risk => risk.Kind == kind),
                        notCheckedBecause is null,
                        notCheckedBecause);
                }),
            ]);
    }

    internal static DesignRiskPosition? PositionOf(PointInMetres? place) => place is { } at
        ? new DesignRiskPosition(Math.Round(at.X, DecimalsOfACentimetre), Math.Round(at.Y, DecimalsOfACentimetre), Math.Round(at.Z, DecimalsOfACentimetre))
        : null;
}
