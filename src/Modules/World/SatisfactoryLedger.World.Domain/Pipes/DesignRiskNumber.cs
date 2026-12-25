using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record DesignRiskNumber(string Name, Rate? PerMinute = null, int? Count = null, double? Metres = null, double? Percent = null)
{
    public static DesignRiskNumber Counted(int count, string one, string many) => new(count == 1 ? one : many, Count: count);
}
