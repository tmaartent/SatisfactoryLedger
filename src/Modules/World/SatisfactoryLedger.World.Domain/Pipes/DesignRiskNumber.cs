using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record DesignRiskNumber(string Name, Rate? PerMinute = null, int? Count = null, double? Metres = null);
