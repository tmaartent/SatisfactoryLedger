namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record LineInPlace(LogisticsKind Kind, IReadOnlyList<(double X, double Y, double Z)> Places)
{
    internal IEnumerable<(double X, double Y, double Z)> WhereItCanBeOnASlab => Kind == LogisticsKind.Lift ? [Places[0], Places[^1]] : Places;
}
