namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>A number that triggered a design risk (#133), with its unit ("m", "m³/min"), for the player to judge how close it is.</summary>
internal sealed record DesignRiskNumber(string Name, double Value, string Unit);
