namespace SatisfactoryLedger.World.Domain;

public sealed record ItemId
{
    private ItemId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }

    public static ItemId Of(string id) => new(id);

    public override string ToString() => Id;
}
