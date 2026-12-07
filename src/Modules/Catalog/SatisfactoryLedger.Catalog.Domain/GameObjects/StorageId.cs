namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record StorageId
{
    private StorageId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static StorageId Of(string id) => new(id);
}
