using SatisfactoryLedger.World.Domain.Arrangement;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangementSettings(
    WorldRectangle? Area,
    double PlotWidthMetres,
    double PlotDepthMetres,
    double RoadXMetres,
    double RoadYMetres,
    int Together,
    double SpotWeight,
    double CeilingMetres,
    IReadOnlyList<WorldRectangle> Exclusions,
    bool SupplyLines = false,
    bool Footprints = false)
{
    public BeltFloor Floor => Footprints
        ? BeltFloor.Of(BeltFloor.FoundationMetres, BeltFloor.FoundationMetres, 0, 0, CeilingMetres)
        : BeltFloor.Of(PlotWidthMetres, PlotDepthMetres, RoadXMetres, RoadYMetres, CeilingMetres);

    public (int X, int Y) Gaps => Footprints ? (BeltFloor.Foundations(RoadXMetres), BeltFloor.Foundations(RoadYMetres)) : (0, 0);
}
