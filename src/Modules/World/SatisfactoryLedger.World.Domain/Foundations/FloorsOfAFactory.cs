namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record FloorsOfAFactory(IReadOnlyList<Floor> FromTheBottomUp, Roof? Roof)
{
    public static readonly FloorsOfAFactory None = new([], Roof: null);
}
