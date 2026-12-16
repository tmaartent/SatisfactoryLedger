namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record ArrangementProposal(
    IReadOnlyDictionary<string, GridRectangle> Places, double Cost, double CostNow, ArrangementStatus Status)
{
    public bool NothingPlaced => Status is ArrangementStatus.NotFound or ArrangementStatus.NoneExists;
}
