namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record StandingMachine(BuildableId Id, Guid? Factory, IReadOnlyList<(double X, double Y)> Footprint, double Feet);
