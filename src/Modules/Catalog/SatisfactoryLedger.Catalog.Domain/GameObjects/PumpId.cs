namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record PumpId
{
    private PumpId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static PumpId Of(string id) => new(id);
}
