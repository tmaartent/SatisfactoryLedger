namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed class Slab
{
    internal Slab(double top, IReadOnlyList<SlabPart> parts)
    {
        Top = top;
        Parts = parts;
    }

    public double Top { get; }

    internal IReadOnlyList<SlabPart> Parts { get; }
}
