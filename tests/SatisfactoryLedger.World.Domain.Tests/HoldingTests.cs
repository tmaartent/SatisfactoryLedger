namespace SatisfactoryLedger.World.Domain.Tests;

public class HoldingTests
{
    private static readonly ItemId Ore = ItemId.Of("Ore");
    private static readonly ItemId Coal = ItemId.Of("Coal");

    [Fact]
    public void What_is_held_is_every_item_of_the_stock_with_some_of_it()
    {
        Assert.Equal([Ore], Holding.Of(new Dictionary<ItemId, decimal> { [Ore] = 3m, [Coal] = 0m }));
        Assert.Equal([Coal], Holding.Of(new Dictionary<ItemId, double> { [Ore] = 0, [Coal] = 0.5 }));
    }

    [Fact]
    public void Nothing_is_held_without_a_stock()
    {
        Assert.Empty(Holding.Of<decimal>(null));
    }
}
