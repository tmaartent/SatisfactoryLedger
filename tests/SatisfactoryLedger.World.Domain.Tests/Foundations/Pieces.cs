using SatisfactoryLedger.World.Domain.Foundations;

namespace SatisfactoryLedger.World.Domain.Tests.Foundations;

internal static class Pieces
{
    public static readonly Rotation Level = new(0, 0, 0, 1);

    public static IReadOnlyList<int?> SlabsOf(IReadOnlyList<FoundationPiece> pieces) => Slabs.Of(pieces).OfEachPiece;

    public static FoundationPiece Foundation(double x = 0, double y = 0, double top = 0, double thickness = 400) =>
        new(FoundationTop.Flat, FoundationSlope.None, 800, 800, thickness, x, y, top - (thickness / 2), Level);

    public static FoundationPiece Ramp(double x = 0, double y = 0, double foot = 0, double rise = 400) =>
        new(FoundationTop.Sloped, FoundationSlope.DownTowardsX, 800, 800, rise, x, y, foot + (rise / 2), Level);

    public static FoundationPiece InvertedRamp(double x = 0, double y = 0, double top = 0) =>
        Foundation(x, y, top) with { Slope = FoundationSlope.DownTowardsX };

    public static FoundationPiece QuarterPipe(double x = 0, double y = 0, double top = 0) =>
        Foundation(x, y, top) with { Top = FoundationTop.Neither };

    public static FoundationPiece Turned(this FoundationPiece piece, double degrees) => piece with { Rotation = About(0, 0, 1, degrees) };

    public static FoundationPiece TiltedSideways(this FoundationPiece piece, double degrees) => piece with { Rotation = About(0, 1, 0, degrees) };

    public static FoundationPiece UpsideDown(this FoundationPiece piece) => piece with { Rotation = About(1, 0, 0, 180) };

    public static FoundationPiece InAWorldTurned(this FoundationPiece piece, double degrees)
    {
        (double sin, double cos) = Math.SinCos(degrees * Math.PI / 180);
        return piece.Turned(degrees) with { X = (piece.X * cos) - (piece.Y * sin), Y = (piece.X * sin) + (piece.Y * cos) };
    }

    private static Rotation About(double x, double y, double z, double degrees)
    {
        (double sin, double cos) = Math.SinCos(degrees * Math.PI / 360);
        return new Rotation(x * sin, y * sin, z * sin, cos);
    }
}
