using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal sealed class DefineFactoryHandler(WorldDbContext db)
{
    public async Task<DefineFactoryOutcome> HandleAsync(DefineFactoryCommand command, CancellationToken cancellationToken)
    {
        SnapshotDocument? latest = await db.LoadLatestOfWorldAsync(command.World, cancellationToken);
        if (latest is null)
        {
            return new DefineFactoryOutcome.UnknownWorld();
        }

        var factory = new StoredFactory { Id = Guid.CreateVersion7(), World = command.World, Name = command.Name.Trim() };
        DefineFactoryOutcome? invalid = WithMachines(factory, command.Machines, latest)
            ?? await ClashAsync(factory, latest, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        db.Factories.Add(factory);
        await db.SaveChangesAsync(cancellationToken);
        return new DefineFactoryOutcome.Defined(factory);
    }

    public async Task<DefineFactoryOutcome> EditAsync(EditFactoryCommand command, CancellationToken cancellationToken)
    {
        StoredFactory? factory = await db.Factories.FindAsync([command.Id], cancellationToken);
        if (factory is null)
        {
            return new DefineFactoryOutcome.UnknownFactory();
        }

        SnapshotDocument? latest = await db.LoadLatestOfWorldAsync(factory.World, cancellationToken);
        if (latest is null)
        {
            return new DefineFactoryOutcome.UnknownWorld();
        }

        factory.Name = command.Name.Trim();
        DefineFactoryOutcome? invalid = WithMachines(factory, command.Machines, latest)
            ?? await ClashAsync(factory, latest, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        await db.SaveChangesAsync(cancellationToken);
        return new DefineFactoryOutcome.Defined(factory);
    }

    private async Task<DefineFactoryOutcome?> ClashAsync(StoredFactory factory, SnapshotDocument latest, CancellationToken cancellationToken)
    {
        List<StoredFactory> stored = await db.Factories.AsNoTracking()
            .Where(existing => existing.World == factory.World)
            .ToListAsync(cancellationToken);
        if (stored.Any(existing => existing.Id != factory.Id && existing.Name == factory.Name))
        {
            return new DefineFactoryOutcome.NameTaken();
        }

        IReadOnlyList<TakenMachine> taken = ClaimedMachines.Among(factory.Machines.Select(machine => machine.Id), factory.Id, latest, stored);
        return taken.Count > 0 ? new DefineFactoryOutcome.MachinesTaken(taken) : null;
    }

    private static DefineFactoryOutcome.NotMachines? WithMachines(StoredFactory factory, IEnumerable<string> ids, SnapshotDocument latest)
    {
        Dictionary<string, BuildableDocument> machines = latest.Buildables
            .Where(buildable => buildable.IsMachineOrGenerator)
            .ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        List<string> distinct = [.. ids.Distinct(StringComparer.Ordinal)];
        string[] notMachines = [.. distinct.Where(id => !machines.ContainsKey(id))];
        if (notMachines.Length > 0)
        {
            return new DefineFactoryOutcome.NotMachines(notMachines);
        }

        factory.Machines = [.. distinct.Order(StringComparer.Ordinal).Select(id => StoredMachine.From(machines[id]))];
        return null;
    }
}
