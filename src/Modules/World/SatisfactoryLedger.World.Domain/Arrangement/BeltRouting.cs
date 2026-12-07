namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record BeltRouting(IReadOnlyList<RoutedBelt> Belts, IReadOnlyList<ArrangementLink> Unrouted)
{
    public int LastResortCrossings => Belts.Sum(belt => belt.LastResortCrossings.Count);
}
