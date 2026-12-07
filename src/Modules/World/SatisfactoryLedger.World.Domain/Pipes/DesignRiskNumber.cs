using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A number that triggered a design risk (#133), so the player can judge how close it is: a rate, or a count.</summary>
/// <param name="PerMinute">A rate in m³ per minute, exact (ADR-0004).</param>
/// <param name="Count">How many of something: branches, buffers.</param>
/// <param name="Metres">A height, in metres: estimated, so not exact.</param>
public sealed record DesignRiskNumber(string Name, Rate? PerMinute = null, int? Count = null, double? Metres = null);
