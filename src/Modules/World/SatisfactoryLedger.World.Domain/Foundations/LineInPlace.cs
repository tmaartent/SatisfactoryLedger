namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record LineInPlace(LogisticsKind Kind, IReadOnlyList<(double X, double Y, double Z)> Places);
