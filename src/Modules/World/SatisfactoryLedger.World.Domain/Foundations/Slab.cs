namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed class Slab
{
    private const double OneFoundation = 800;

    private readonly Lazy<bool> isWiderThanOneFoundation;

    internal Slab(double top, IReadOnlyList<SlabPart> parts)
    {
        Top = top;
        Parts = parts;
        isWiderThanOneFoundation = new Lazy<bool>(() => parts
            .SelectMany(part => part.Ground.AcrossItsSides)
            .DistinctBy(way => Math.Round(Math.Atan(way.Y / way.X), 3))
            .All(way => ReachesFurtherThanOneFoundation(way.X, way.Y)));
    }

    public double Top { get; }

    internal IReadOnlyList<SlabPart> Parts { get; }

    internal double Underside => Parts.Max(part => part.Underside);

    internal bool IsWiderThanOneFoundation => isWiderThanOneFoundation.Value;

    private bool ReachesFurtherThanOneFoundation(double x, double y)
    {
        (double from, double to) = (double.PositiveInfinity, double.NegativeInfinity);
        foreach (SlabPart part in Parts)
        {
            (double partFrom, double partTo) = part.Ground.ReachAlong(x, y);
            (from, to) = (Math.Min(from, partFrom), Math.Max(to, partTo));
            if (to - from > OneFoundation + Tolerance.Centimetres)
            {
                return true;
            }
        }

        return false;
    }
}
