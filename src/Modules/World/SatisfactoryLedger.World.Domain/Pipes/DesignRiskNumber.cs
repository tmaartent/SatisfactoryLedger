namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A number that triggered a design risk (#133), with its unit, so the player can judge how close it is.</summary>
public sealed record DesignRiskNumber(string Name, double Value, string Unit);
