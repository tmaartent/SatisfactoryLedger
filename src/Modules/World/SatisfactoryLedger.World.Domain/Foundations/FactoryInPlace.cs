namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record FactoryInPlace(
    IReadOnlyList<StandingMachine> Machines,
    IReadOnlyList<StandingLogistics> Logistics,
    IReadOnlyList<(double X, double Y, double Z)> AlongItsConnections);
