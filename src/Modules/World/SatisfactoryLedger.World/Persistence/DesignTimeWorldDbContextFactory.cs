using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SatisfactoryLedger.World.Persistence;

internal sealed class DesignTimeWorldDbContextFactory : IDesignTimeDbContextFactory<WorldDbContext>
{
    public WorldDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<WorldDbContext>();
        WorldDbContext.Configure(options, "Host=localhost;Database=design-time");
        return new WorldDbContext(options.Options);
    }
}
