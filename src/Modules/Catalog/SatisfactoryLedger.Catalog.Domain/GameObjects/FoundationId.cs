namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record FoundationId
{
    private FoundationId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static FoundationId Of(string id) => new(id);
}
