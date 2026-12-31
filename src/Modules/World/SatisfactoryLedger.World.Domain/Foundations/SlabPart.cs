namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed record SlabPart(GroundCovered Ground, double Top, double Underside)
{
    public bool CarriesFeetAt(double height) => Math.Abs(Top - height) <= Tolerance.Centimetres;
}
