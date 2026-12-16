using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Factories;

namespace SatisfactoryLedger.World.Persistence;

internal sealed class WorldDbContext(DbContextOptions<WorldDbContext> options) : DbContext(options)
{
    public const string Schema = "world";

    public const string ConnectionStringName = "ledger";

    public DbSet<StoredSnapshot> Snapshots => Set<StoredSnapshot>();

    public DbSet<StoredFactory> Factories => Set<StoredFactory>();

    public DbSet<StoredAnalysis> Analyses => Set<StoredAnalysis>();

    public DbSet<StoredResults.StoredResult> Results => Set<StoredResults.StoredResult>();

    public DbSet<Arrangement.StoredArrangement> Arrangements => Set<Arrangement.StoredArrangement>();

    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string? connectionString)
    {
        return options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", Schema))
            .UseSnakeCaseNamingConvention();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WorldDbContext).Assembly);
    }
}