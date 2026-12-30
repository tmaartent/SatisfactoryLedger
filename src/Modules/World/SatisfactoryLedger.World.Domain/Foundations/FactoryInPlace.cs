namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record FactoryInPlace(
    IReadOnlyList<StandingMachine> Machines,
    IReadOnlyList<StandingLogistics> Logistics,
    IReadOnlyList<LineInPlace> Lines);
