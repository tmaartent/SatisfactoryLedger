using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed record Recipe(IReadOnlyDictionary<ItemId, Rate> Inputs, IReadOnlyDictionary<ItemId, Rate> Outputs)
{
    public IReadOnlyDictionary<ItemId, decimal> Batches { get; init; } = new Dictionary<ItemId, decimal>();
}
