using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using SatisfactoryLedger.Catalog.Domain.Map;

namespace SatisfactoryLedger.Catalog.Persistence.Configurations;

internal sealed class MapArtConfiguration : IEntityTypeConfiguration<MapArt>
{
    public void Configure(EntityTypeBuilder<MapArt> art)
    {
        art.ToTable("map_art");
        art.Property<int>("Id");
        art.HasKey("Id");
        art.Property(a => a.GameVersion).HasMaxLength(50);
        art.Property(a => a.X0);
        art.Property(a => a.Y0);
        art.Property(a => a.Width);
        art.Property(a => a.Height);
        art.Ignore(a => a.Bounds);
        art.OwnsMany(a => a.Tiles, tile =>
        {
            tile.ToTable("map_art_tiles");
            tile.WithOwner().HasForeignKey("MapArtId");
            tile.HasKey("MapArtId", nameof(MapArtTile.Column), nameof(MapArtTile.Row));
            tile.Property(t => t.ContentType).HasMaxLength(50);
        });
        art.Navigation(a => a.Tiles).UsePropertyAccessMode(PropertyAccessMode.Property);
    }
}
