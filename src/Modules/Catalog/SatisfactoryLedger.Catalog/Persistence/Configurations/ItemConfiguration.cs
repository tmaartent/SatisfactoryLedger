using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.Persistence.Configurations;

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> item)
    {
        item.HasKey(i => i.Id);
        item.Property(i => i.Id).HasConversion(id => id.Id, value => ItemId.Of(value));
        item.Property(i => i.Name);
        item.Property(i => i.ItemForm).HasConversion<string>();
        item.Property(i => i.IsRawResource);
        item.Property(i => i.StackSize);
        item.Property(i => i.FluidColour).HasMaxLength(7);
        item.Property(i => i.IsGas);
        item.Property(i => i.EnergyMegajoules);
        item.Property(i => i.IsInGame);
    }
}