namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed record SlabPart(IReadOnlyList<Corner> Outline, Corner Middle, double Underside)
{
    public double Top => Middle.Z;
}
