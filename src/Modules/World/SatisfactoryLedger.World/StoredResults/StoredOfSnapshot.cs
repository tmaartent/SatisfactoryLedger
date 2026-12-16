namespace SatisfactoryLedger.World.StoredResults;

internal sealed record StoredOfSnapshot(bool Found, string? Content, string? Error)
{
    public static readonly StoredOfSnapshot NoSnapshot = new(false, null, null);

    public static readonly StoredOfSnapshot Pending = new(true, null, null);

    public static StoredOfSnapshot Ready(string content) => new(true, content, null);

    public static StoredOfSnapshot Failed(string error) => new(true, null, error);
}
