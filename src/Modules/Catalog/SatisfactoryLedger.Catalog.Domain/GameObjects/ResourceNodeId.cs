namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record ResourceNodeId
{
    private ResourceNodeId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static ResourceNodeId Of(string id) => new(id);
}