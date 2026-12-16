namespace SatisfactoryLedger.World.Domain.Rails;

public interface IRailRisk<out TKind>
    where TKind : struct, Enum
{
    TKind Kind { get; }
}
