namespace SatisfactoryLedger.World.StoredResults;

internal sealed record StoredAnswer<T>(ResultKind Kind, string Path, string FailedTitle, string FailedCode, Func<string, T?> From)
    where T : class;
