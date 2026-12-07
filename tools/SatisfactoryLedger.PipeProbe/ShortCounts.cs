namespace SatisfactoryLedger.PipeProbe;

internal sealed record ShortCounts(
    IReadOnlySet<string> Today,
    IReadOnlySet<string> Design,
    IReadOnlySet<string> Max);
