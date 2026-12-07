namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record BuildableId
{
    private BuildableId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static BuildableId Of(string id) => new(id);
}
