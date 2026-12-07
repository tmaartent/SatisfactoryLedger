namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record FootprintId
{
    private FootprintId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static FootprintId Of(string id) => new(id);
}