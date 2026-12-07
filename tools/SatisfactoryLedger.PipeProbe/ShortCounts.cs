namespace SatisfactoryLedger.PipeProbe;

/// <summary>The pipes short of head lift in each scenario rule 10 sets side by side.</summary>
internal sealed record ShortCounts(
    IReadOnlySet<string> Today,
    IReadOnlySet<string> Design,
    IReadOnlySet<string> Max,
    IReadOnlySet<string> MaxNoBuffers,
    IReadOnlySet<string> MaxFull);
