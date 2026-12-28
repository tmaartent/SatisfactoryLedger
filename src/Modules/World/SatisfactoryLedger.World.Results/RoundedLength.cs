namespace SatisfactoryLedger.World.Results;

public static class RoundedLength
{
    internal const int DecimalsOfACentimetre = 2;

    public static double Of(double metres) => Math.Round(metres, DecimalsOfACentimetre);
}
