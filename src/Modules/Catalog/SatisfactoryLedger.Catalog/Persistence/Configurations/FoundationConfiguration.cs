using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.Persistence.Configurations;

internal sealed class FoundationConfiguration : IEntityTypeConfiguration<Foundation>
{
    public void Configure(EntityTypeBuilder<Foundation> foundation)
    {
        foundation.HasKey(f => f.Id);
        foundation.Property(f => f.Id).HasConversion(id => id.Id, value => FoundationId.Of(value));
        foundation.Property(f => f.Shape).HasConversion<string>();
        foundation.Property(f => f.SizeX);
        foundation.Property(f => f.SizeY);
        foundation.Property(f => f.Height);
        foundation.Property(f => f.IsInGame);
    }
}
