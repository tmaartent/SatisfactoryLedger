namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record Roof(double Height, double Underside, IReadOnlyList<int> Slabs);
