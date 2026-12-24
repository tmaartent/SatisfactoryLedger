using System.Numerics;

namespace SatisfactoryLedger.World.Domain;

public static class Holding
{
    public static HashSet<ItemId> Of<TAmount>(IReadOnlyDictionary<ItemId, TAmount>? stock)
        where TAmount : INumber<TAmount> =>
        [.. (stock ?? new Dictionary<ItemId, TAmount>()).Where(entry => entry.Value > TAmount.Zero).Select(entry => entry.Key)];
}
