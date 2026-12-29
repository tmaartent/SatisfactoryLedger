namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record FoundationPiece(
    FoundationTop Top,
    FoundationSlope Slope,
    double SizeX,
    double SizeY,
    double Height,
    double X,
    double Y,
    double Z,
    Rotation Rotation);
