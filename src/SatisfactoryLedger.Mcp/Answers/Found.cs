namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record Found<T>(int Total, string? LeftOut, IReadOnlyList<T> Matches)
{
    public Found<TNext> Map<TNext>(Func<T, TNext> map) => new(Total, LeftOut, [.. Matches.Select(map)]);
}
