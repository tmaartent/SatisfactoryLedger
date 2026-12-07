using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed record ItemOffer(ItemId Item, Rate PerMinute)
{
    public static ItemOffer Extracting(ItemId resource, Rate extractionRate, Purity purity, ClockSpeed clockSpeed) =>
        new(resource, extractionRate * clockSpeed * Multiplier(purity));

    private static decimal Multiplier(Purity purity) => purity switch
    {
        Purity.Impure => 0.5m,
        Purity.Normal => 1m,
        Purity.Pure => 2m,
        _ => throw new ArgumentOutOfRangeException(nameof(purity), purity, null),
    };
}