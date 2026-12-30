using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal sealed class FactoriesOnSlabs
{
    private static readonly FootprintDocument OfAnUnknownBuilding = new("", -100, -100, 100, 100);

    private readonly Dictionary<string, BuildableDocument> buildables;

    private readonly Slabs? slabs;

    private readonly Dictionary<BuildableId, StandingMachine> machines = [];

    private readonly ILookup<Guid, int> slabsOf;

    public FactoriesOnSlabs(
        SnapshotDocument snapshot,
        Dictionary<string, BuildableDocument> buildables,
        FoundationsDocument? foundations,
        IReadOnlyDictionary<BuildableId, Guid> owners)
    {
        this.buildables = buildables;
        slabs = owners.Count == 0 ? null : foundations?.ToSlabs();
        if (slabs is null)
        {
            slabsOf = Array.Empty<int>().ToLookup(_ => Guid.Empty);
            return;
        }

        foreach (StandingMachine machine in Machines(snapshot, owners))
        {
            machines[machine.Id] = machine;
        }

        slabsOf = slabs.OwnersAmong(machines.Values)
            .Index()
            .Where(slab => slab.Item is not null)
            .ToLookup(slab => slab.Item!.Value, slab => slab.Index);
    }

    public IReadOnlyList<int> SlabsOf(Guid factory) => [.. slabsOf[factory]];

    public FloorsOfAFactory FloorsOf(IEnumerable<BuildableId> itsMachines, IEnumerable<string> ownLogistics, IEnumerable<string> connectedLogistics)
    {
        if (slabs is null)
        {
            return FloorsOfAFactory.None;
        }

        return slabs.FloorsOf(new FactoryInPlace(
            [.. itsMachines.Select(machines.GetValueOrDefault).OfType<StandingMachine>()],
            [
                .. ownLogistics.Select(id => buildables[id])
                    .Where(piece => piece.Curve is not { Count: > 0 } && piece.Position is not null)
                    .Select(piece => new StandingLogistics(BuildableId.Of(piece.Id), piece.Position!.X, piece.Position.Y, piece.Position.Z)),
            ],
            [.. connectedLogistics.SelectMany(id => PlacesOf(buildables[id])).Select(place => (place.X, place.Y, place.Z))]));
    }

    private static IEnumerable<PositionDocument> PlacesOf(BuildableDocument piece) => piece switch
    {
        { Curve: { Count: > 0 } curve } => CurvePointDocument.Along(curve),
        { Position: { } position } => [position],
        _ => [],
    };

    private static IEnumerable<StandingMachine> Machines(SnapshotDocument snapshot, IReadOnlyDictionary<BuildableId, Guid> owners)
    {
        Dictionary<string, FootprintDocument> footprints = (snapshot.Footprints ?? []).ToDictionary(footprint => footprint.Id, StringComparer.Ordinal);
        foreach (BuildableDocument machine in snapshot.Buildables.Where(buildable => buildable.IsMachineOrGenerator))
        {
            if (machine.Position is { } position)
            {
                var id = BuildableId.Of(machine.Id);
                yield return new StandingMachine(
                    id,
                    owners.TryGetValue(id, out Guid owner) ? owner : null,
                    footprints.GetValueOrDefault(machine.ClassName, OfAnUnknownBuilding).CornersAt(position, machine.Yaw),
                    position.Z);
            }
        }
    }
}
