namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehicleRoute(IReadOnlyList<VehicleLeg> Legs)
{
    public double? LengthMetres { get; } = Legs.Count > 0 && Legs.All(leg => leg.Problem is null) ? Legs.Sum(leg => leg.LengthMetres) : null;
}
