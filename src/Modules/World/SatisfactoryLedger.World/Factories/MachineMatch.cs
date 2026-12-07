using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal sealed record MachineMatch(IReadOnlyList<BuildableId> Ids, IReadOnlyList<StoredMachine> Missing)
{
    public const double RebuiltWithinCentimetres = 100;

    public static IReadOnlyList<MachineMatch> In(SnapshotDocument snapshot, IReadOnlyList<StoredFactory> factories)
    {
        Dictionary<string, BuildableDocument> snapshotMachines = snapshot.Buildables
            .Where(buildable => buildable.IsMachineOrGenerator)
            .ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        HashSet<string> taken = [.. factories.SelectMany(factory => factory.Machines).Select(machine => machine.Id).Where(snapshotMachines.ContainsKey)];

        Dictionary<string, string?> replacements = new(StringComparer.Ordinal);
        foreach (StoredMachine machine in factories.Order(StoredFactory.OldestFirst).SelectMany(factory => factory.Machines))
        {
            if (!snapshotMachines.ContainsKey(machine.Id) && !replacements.ContainsKey(machine.Id))
            {
                replacements[machine.Id] = Replacement(machine);
            }
        }

        return [.. factories.Select(factory => Matched(factory.Machines))];

        MachineMatch Matched(List<StoredMachine> machines)
        {
            List<BuildableId> ids = [];
            List<StoredMachine> missing = [];
            foreach (StoredMachine machine in machines)
            {
                string? id = snapshotMachines.ContainsKey(machine.Id) ? machine.Id : replacements[machine.Id];
                if (id is null)
                {
                    missing.Add(machine);
                }

                ids.Add(BuildableId.Of(id ?? machine.Id));
            }

            return new MachineMatch(ids, missing);
        }

        string? Replacement(StoredMachine machine)
        {
            if (machine is not { X: { } x, Y: { } y, Z: { } z })
            {
                return null;
            }

            string? closest = snapshotMachines.Values
                .Where(candidate => candidate.ClassName == machine.ClassName && candidate.Position is not null && !taken.Contains(candidate.Id))
                .Select(candidate => (candidate.Id, Distance: Distance(candidate.Position!, x, y, z)))
                .Where(candidate => candidate.Distance <= RebuiltWithinCentimetres)
                .OrderBy(candidate => candidate.Distance)
                .Select(candidate => candidate.Id)
                .FirstOrDefault();
            if (closest is not null)
            {
                taken.Add(closest);
            }

            return closest;
        }
    }

    private static double Distance(PositionDocument position, double x, double y, double z) =>
        Math.Sqrt(Math.Pow(position.X - x, 2) + Math.Pow(position.Y - y, 2) + Math.Pow(position.Z - z, 2));
}
