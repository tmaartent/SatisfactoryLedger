using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal static class SlabsOfFactories
{
    private static readonly FootprintDocument OfAnUnknownBuilding = new("", -100, -100, 100, 100);

    public static ILookup<Guid, int> In(SnapshotDocument snapshot, FoundationsDocument? foundations, IReadOnlyDictionary<BuildableId, Guid> owners)
    {
        if (foundations is null || owners.Count == 0)
        {
            return Array.Empty<int>().ToLookup(_ => Guid.Empty);
        }

        return foundations.ToSlabs().OwnersAmong(Machines(snapshot, owners))
            .Index()
            .Where(slab => slab.Item is not null)
            .ToLookup(slab => slab.Item!.Value, slab => slab.Index);
    }

    private static IEnumerable<StandingMachine> Machines(SnapshotDocument snapshot, IReadOnlyDictionary<BuildableId, Guid> owners)
    {
        Dictionary<string, FootprintDocument> footprints = (snapshot.Footprints ?? []).ToDictionary(footprint => footprint.Id, StringComparer.Ordinal);
        foreach (BuildableDocument machine in snapshot.Buildables.Where(buildable => buildable.IsMachineOrGenerator))
        {
            if (machine.Position is { } position)
            {
                yield return new StandingMachine(
                    owners.TryGetValue(BuildableId.Of(machine.Id), out Guid owner) ? owner : null,
                    footprints.GetValueOrDefault(machine.ClassName, OfAnUnknownBuilding).CornersAt(position, machine.Yaw),
                    position.Z);
            }
        }
    }
}
