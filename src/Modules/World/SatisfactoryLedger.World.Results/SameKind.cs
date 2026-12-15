namespace SatisfactoryLedger.World.Results;

public static class SameKind
{
    public static TKind As<TKind>(this Enum kind)
        where TKind : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(kind);
        return Enum.TryParse(kind.ToString(), out TKind same) && Enum.IsDefined(same)
            ? same
            : throw new ArgumentOutOfRangeException(nameof(kind), kind, $"{typeof(TKind).FullName} has no kind named {kind}.");
    }
}
