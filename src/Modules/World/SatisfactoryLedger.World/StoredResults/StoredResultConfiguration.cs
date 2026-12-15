using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using SatisfactoryLedger.World.Persistence;

namespace SatisfactoryLedger.World.StoredResults;

internal sealed class StoredResultConfiguration : IEntityTypeConfiguration<StoredResult>
{
    public void Configure(EntityTypeBuilder<StoredResult> result)
    {
        result.ToTable("snapshot_results");
        result.HasKey(r => new { r.SnapshotId, r.Kind });
        result.HasOne<StoredSnapshot>().WithMany().HasForeignKey(r => r.SnapshotId).OnDelete(DeleteBehavior.Cascade);
        result.Property(r => r.Kind).HasConversion<string>();
        result.Property(r => r.Status).HasConversion<string>();
        result.HasIndex(r => r.Status);
        result.Property(r => r.Version);
        result.Property(r => r.ComputedAt);
        result.Property(r => r.Duration);
        result.Property(r => r.Error);
        result.Property(r => r.Content).HasColumnType("jsonb");
        result.Ignore(r => r.IsCurrent);
    }
}
