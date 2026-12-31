namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed record SlabInAFactory(int Number, Slab Slab, GroundInside Ground, bool IsUsed)
{
    private const double LeastHeightOfAFloor = 400;

    private const double LeastShareOfASlabAbove = 0.75;

    public int Squares { get; } = Ground.Squares;

    public double Top => Slab.Top;

    public bool IsEmpty => !IsUsed && Slab.IsWiderThanOneFoundation;

    public bool StartsAFloor(IReadOnlyList<SlabInAFactory> all) => IsUsed && Slab.IsWiderThanOneFoundation && !IsSubfloor(all);

    public static bool IsAFloorHigher(double above, double below) => above - below >= LeastHeightOfAFloor - Tolerance.Centimetres;

    private bool IsSubfloor(IReadOnlyList<SlabInAFactory> all)
    {
        int biggestAbove = all
            .Where(other => IsAFloorHigher(other.Top, Top) && other.Ground.Meets(Ground))
            .Select(other => other.Squares)
            .DefaultIfEmpty()
            .Max();
        return biggestAbove > 0 && TogetherWithThoseBeside(all).Squares < LeastShareOfASlabAbove * biggestAbove;
    }

    private GroundInside TogetherWithThoseBeside(IReadOnlyList<SlabInAFactory> all)
    {
        GroundInside together = Ground.Empty();
        foreach (SlabInAFactory other in all)
        {
            if (other.Slab.IsWiderThanOneFoundation && !IsAFloorHigher(other.Top, Top) && !IsAFloorHigher(Top, other.Top))
            {
                together.Add(other.Ground);
            }
        }

        return together;
    }
}
