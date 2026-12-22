namespace SatisfactoryLedger.World.Domain.Risks;

public interface IRisk<out TKind>
    where TKind : struct, Enum
{
    TKind Kind { get; }
}
