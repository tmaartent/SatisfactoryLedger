namespace SatisfactoryLedger.World.Results;

public static class SameKind
{
    public static TKind As<TKind>(this Enum kind)
        where TKind : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(kind);
        string name = kind.ToString();
        return !IsNumber(name) && Enum.TryParse(name, out TKind same)
            ? same
            : throw new ArgumentOutOfRangeException(nameof(kind), kind, $"{typeof(TKind).FullName} has no kind named {kind}.");
    }

    private static bool IsNumber(string name) => char.IsAsciiDigit(name[0]) || name[0] == '-';
}
