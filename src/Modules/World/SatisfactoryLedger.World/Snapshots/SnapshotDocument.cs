using System.Text.Json;
using System.Text.Json.Serialization;

using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;
using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

/// <summary>
/// The stored content of a world snapshot (ADR-0016): everything the save said, plus what the Catalog said about the
/// recipes, extractors, belts and nodes it uses, at import. A plain document of our own, so the domain model stays
/// free of persistence.
/// </summary>
internal sealed record SnapshotDocument(
    int Version,
    IReadOnlyList<BuildableDocument> Buildables,
    IReadOnlyList<ConnectionDocument> Connections,
    IReadOnlyList<RecipeDocument> Recipes,
    IReadOnlyList<string> UnknownRecipes,
    IReadOnlyList<UnsupportedDocument> Unsupported,
    IReadOnlyList<ExtractorDocument> Extractors,
    IReadOnlyList<TransportTierDocument> TransportTiers,
    IReadOnlyList<ResourceNodeDocument> ResourceNodes,
    IReadOnlyList<string> Fluids,
    IReadOnlyList<FootprintDocument>? Footprints = null,
    IReadOnlyList<GeneratorDocument>? Generators = null,
    IReadOnlyList<DronePortDocument>? DronePorts = null,
    IReadOnlyList<StorageDocument>? Storages = null,
    IReadOnlyDictionary<string, int>? StackSizes = null,
    IReadOnlyDictionary<string, decimal>? DepotStock = null,
    IReadOnlyList<PipeLinkDocument>? PipeLinks = null,
    IReadOnlyList<PumpDocument>? Pumps = null,
    IReadOnlyList<string>? Gases = null)
{
    /// <summary>
    /// Version 2 added extractors, transport tiers, resource nodes and fluids; a version 1 snapshot has none of them.
    /// Version 3 added the stock of stations and containers; a version 2 snapshot has none.
    /// Version 4 added splitter rules, merger priorities and the ports of connections; a version 3 snapshot has none.
    /// Version 5 added the curves of belts and pipes, which way buildables face, and the footprints of the buildings it
    /// has (ADR-0020); a version 4 snapshot has none of them.
    /// Version 6 added contents: what's on belts, lifts, splitters and mergers, and in machines; a version 5 snapshot has none.
    /// Version 7 added generators: the fuel each burns, its clock speed, and the Catalog's generators (BR-A8); in a
    /// version 6 snapshot every generator takes everything, as before.
    /// Version 8 added drones: each home port's route, and the Catalog's drone port (BR-A16); in a version 7 snapshot
    /// every drone port takes its fuel from what's left, as before.
    /// Version 9 made each pipe network one hub (BR-A6); a version 8 snapshot keeps the pipe directions guessed at import.
    /// Version 10 added the volumes of footprints, to draw buildings in 3D; a version 9 snapshot has none.
    /// Version 11 gave lifts a curve, straight from where they stand to their top, to draw them at full height; in a
    /// version 10 snapshot lifts have none, and stay a point on the map and a cube in 3D.
    /// Version 12 added what inventories hold and how much fits (BR-A7): the storage sizes, the stack sizes of what's
    /// held, what loading stations and the dimensional depot hold. In a version 11 snapshot everything takes everything,
    /// as before.
    /// Version 13 added which pipes touch, to follow a pipe piece by piece through its network (decided 2026-11-18); in a
    /// version 12 snapshot pipes aren't followed.
    /// Version 14 added the loose ends of belts, lifts and pipes: ends connected to nothing (asked 2026-11-23); a version
    /// 13 snapshot knows none.
    /// Version 15 added the fluid in pipes, pumps and junctions, which way each pump pushes, the Catalog's pumps and which
    /// fluids are gases, to estimate head lift (BR-A22); a version 14 snapshot knows none of them, and has no estimate.
    /// Version 16 added whether a pump has a power line, and a valve's direction and flow limit (rules 6, 21 and 23 of the
    /// Pipeline Manual); a version 15 snapshot knows none of them.
    /// </summary>
    public const int CurrentVersion = 16;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>A snapshot of a save, with what <paramref name="catalog"/> says about what it uses. Unknown recipes are listed (BR-W10).</summary>
    public static SnapshotDocument Create(SavedWorld saved, CatalogCopy catalog)
    {
        HashSet<string> used = [.. saved.Buildables.OfType<SavedMachine>().Select(machine => machine.Recipe).OfType<string>()];
        List<RecipeDocument> known = [.. catalog.Recipes.Where(recipe => used.Contains(recipe.Id)).Select(RecipeDocument.From)];
        HashSet<string> knownIds = [.. known.Select(recipe => recipe.Id)];

        HashSet<string> classes = [.. saved.Buildables.Select(buildable => buildable.ClassName)];
        HashSet<string> nodes = [.. saved.Buildables.OfType<SavedProvider>().Select(provider => provider.Node).OfType<string>()];
        List<ResourceNodeDocument> nodesUsed = [.. catalog.ResourceNodes.Where(node => nodes.Contains(node.Name))
            .Select(node => new ResourceNodeDocument(node.Name, node.Resource, node.Purity))];
        List<GeneratorDocument> generators = [.. catalog.Generators.Where(generator => classes.Contains(generator.Id))
            .OrderBy(generator => generator.Id, StringComparer.Ordinal).Select(GeneratorDocument.From)];
        HashSet<string> items = ItemsUsed(saved, known, nodesUsed, generators);
        HashSet<string> fluids = [.. catalog.Items.Where(item => item.IsFluid).Select(item => item.Id)];
        HashSet<string> fuelsHeld = [.. saved.Buildables.SelectMany(buildable => buildable.Burns ?? new HashSet<string>())];
        List<DronePortDocument> dronePorts = [.. (catalog.DronePorts ?? []).Where(port => classes.Contains(port.Id))
            .OrderBy(port => port.Id, StringComparer.Ordinal).Select(port => DronePortDocument.From(port, fuelsHeld))];
        HashSet<string> held = ItemsHeld(saved);

        return new SnapshotDocument(
            CurrentVersion,
            [.. saved.Buildables.Select(buildable => BuildableDocument.From(buildable, fluids))],
            [.. saved.Connections.Select(connection => new ConnectionDocument(connection.From.Id, connection.To.Id, connection.FromPort, connection.ToPort))],
            known,
            [.. used.Where(id => !knownIds.Contains(id)).Order(StringComparer.Ordinal)],
            [.. saved.Unsupported.Select(unsupported => new UnsupportedDocument(unsupported.ClassName, unsupported.Count))],
            [.. catalog.Extractors.Where(extractor => classes.Contains(extractor.Id))
                .Select(extractor => new ExtractorDocument(extractor.Id, extractor.AmountPerCycle, extractor.CycleSeconds))],
            [.. catalog.TransportTiers.Where(tier => classes.Contains(tier.Id))
                .Select(tier => new TransportTierDocument(tier.Id, tier.CapacityPerMinute))],
            nodesUsed,
            [.. catalog.Items.Where(item => item.IsFluid && items.Contains(item.Id)).Select(item => item.Id).Order(StringComparer.Ordinal)],
            [.. catalog.Footprints.Where(footprint => classes.Contains(footprint.Id)).OrderBy(footprint => footprint.Id, StringComparer.Ordinal)
                .Select(footprint => new FootprintDocument(footprint.Id, footprint.MinX, footprint.MinY, footprint.MaxX, footprint.MaxY,
                    [.. footprint.Volumes.Select(v => new VolumeDocument(
                        v.MinX, v.MinY, v.MinZ, v.MaxX, v.MaxY, v.MaxZ, v.RotationX, v.RotationY, v.RotationZ, v.RotationW, v.OffsetX, v.OffsetY, v.OffsetZ))]))],
            generators,
            dronePorts,
            [.. (catalog.Storages ?? []).Where(storage => classes.Contains(storage.Id)).OrderBy(storage => storage.Id, StringComparer.Ordinal)
                .Select(storage => new StorageDocument(storage.Id, storage.Slots, storage.FluidCubicMetres))],
            // Of what's held, and of what the recipes make: a machine's room for its next batch (BR-A7).
            catalog.Items.Where(item => (held.Contains(item.Id) || items.Contains(item.Id)) && item.StackSize > 0)
                .ToDictionary(item => item.Id, item => item.StackSize, StringComparer.Ordinal),
            saved.DepotStock.Count > 0 ? saved.DepotStock : null,
            saved.PipeLinks.Count > 0 ? [.. saved.PipeLinks.Select(link => new PipeLinkDocument(link.A.Id, link.B.Id))] : null,
            [.. (catalog.Pumps ?? []).Where(pump => classes.Contains(pump.Id)).OrderBy(pump => pump.Id, StringComparer.Ordinal)
                .Select(pump => new PumpDocument(pump.Id, pump.DesignHeadLiftMetres))],
            [.. catalog.Items.Where(item => item.IsGas && items.Contains(item.Id)).Select(item => item.Id).Order(StringComparer.Ordinal)]);
    }

    /// <summary>Per pipe (or junction, pump or buffer), the ones it touches, both ways; none in snapshots from before them.</summary>
    public ILookup<string, string> PipeNeighbours() =>
        (PipeLinks ?? []).SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) }).ToLookup(link => link.From, link => link.To, StringComparer.Ordinal);

    /// <summary>
    /// The pipe networks (BR-A6): each the set of pieces that touch, every pipe, junction, pump, valve and fluid buffer in
    /// exactly one. A piece that touches nothing is a network of its own, as is every piece in a snapshot from before
    /// pipe links.
    /// </summary>
    public IReadOnlyList<IReadOnlySet<string>> PipeNetworks()
    {
        ILookup<string, string> touching = PipeNeighbours();
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<IReadOnlySet<string>> networks = [];
        IEnumerable<string> pieces = Buildables
            .Where(buildable => buildable.IsPipePiece)
            .Select(buildable => buildable.Id);
        foreach (string start in pieces.Concat(touching.Select(piece => piece.Key)))
        {
            if (!seen.Add(start))
            {
                continue;
            }

            List<string> network = [start];
            for (int next = 0; next < network.Count; next++)
            {
                network.AddRange(touching[network[next]].Where(seen.Add));
            }

            networks.Add(network.ToHashSet(StringComparer.Ordinal));
        }

        return networks;
    }

    /// <summary>What any inventory of the save holds, and what the dimensional depot holds: their stack sizes decide "full" (BR-A7).</summary>
    public static HashSet<string> ItemsHeld(SavedWorld saved) =>
    [
        .. saved.Buildables.SelectMany(buildable => buildable.Stock?.Keys ?? Enumerable.Empty<string>()),
        .. saved.DepotStock.Keys,
    ];

    /// <summary>The items a save's recipes take and make, and its providers extract.</summary>
    public static HashSet<string> ItemsUsed(
        SavedWorld saved, IEnumerable<RecipeDocument> recipes, IEnumerable<ResourceNodeDocument> nodes, IEnumerable<GeneratorDocument> generators) =>
    [
        .. recipes.SelectMany(recipe => recipe.Inputs.Concat(recipe.Outputs)).Select(ingredient => ingredient.Item),
        .. saved.Buildables.OfType<SavedProvider>().Select(provider => provider.Resource).OfType<string>(),
        .. nodes.Select(node => node.Resource),
        // A generator's fuel, water and waste: water and fluid fuels must be known as fluids for the pipes (step 14).
        .. generators.SelectMany(generator => generator.Fuels)
            .SelectMany(fuel => new[] { fuel.Fuel, fuel.Supplemental, fuel.Byproduct }).OfType<string>(),
    ];

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static SnapshotDocument FromJson(string json)
    {
        SnapshotDocument document = JsonSerializer.Deserialize<SnapshotDocument>(json, Json)
            ?? throw new JsonException("A snapshot document can't be empty");

        return document.Version switch
        {
            CurrentVersion => document,
            // Imported before stock, splitter rules and ports, or curves were read: everything else is the same.
            2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 => document with { Version = CurrentVersion },
            // Imported before rates were copied: it traces as before, but the flow analysis knows no rates.
            1 => document with { Version = CurrentVersion, Extractors = [], TransportTiers = [], ResourceNodes = [], Fluids = [] },
            _ => throw new NotSupportedException($"Snapshot document version {document.Version} is not supported"),
        };
    }

    public SnapshotCounts Counts() => new(
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Machine),
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Provider),
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Consumer),
        // A pipe network's hub isn't built by the player (BR-A6): not counted.
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Logistics && buildable.Kind != LogisticsKind.PipeNetwork),
        Connections.Count);

    /// <summary>The world as a network the flow analysis can run on.</summary>
    public FlowNetwork ToFlowNetwork() => WorldFlow.From(ToWorldGraph(), Fluids.Select(ItemId.Of));

    /// <summary>The world as a graph the domain can trace and analyse, with the rates the Catalog gave at import.</summary>
    public WorldGraph ToWorldGraph()
    {
        var copied = new CopiedCatalog(
            Recipes.ToDictionary(recipe => recipe.Id, StringComparer.Ordinal),
            Extractors.ToDictionary(extractor => extractor.Id, StringComparer.Ordinal),
            TransportTiers.ToDictionary(tier => tier.Id, StringComparer.Ordinal),
            ResourceNodes.ToDictionary(node => node.Name, StringComparer.Ordinal),
            (Generators ?? []).ToDictionary(generator => generator.Id, StringComparer.Ordinal))
        {
            Storages = (Storages ?? []).ToDictionary(storage => storage.Id, StringComparer.Ordinal),
            StackSizes = StackSizesOf(),
            Depot = DepotStock is { Count: > 0 } depot ? DepotOf(depot) : null,
        };

        IReadOnlyDictionary<BuildableId, FuelBurn> fuelBurns = DroneFuelBurns();
        return new WorldGraph(
            Buildables.Select(buildable => buildable.ToBuildable(copied, fuelBurns.GetValueOrDefault(BuildableId.Of(buildable.Id)))),
            Connections.Select(connection => new Connection(BuildableId.Of(connection.From), BuildableId.Of(connection.To), connection.FromPort, connection.ToPort)));
    }

    private Dictionary<ItemId, int> StackSizesOf() =>
        (StackSizes ?? new Dictionary<string, int>()).ToDictionary(entry => ItemId.Of(entry.Key), entry => entry.Value);

    /// <summary>BR-A7: the depot, with its limit per item read from what it holds (the save doesn't store its upgrades).</summary>
    private Inventory DepotOf(IReadOnlyDictionary<string, decimal> depot)
    {
        Dictionary<ItemId, decimal> holds = depot.ToDictionary(entry => ItemId.Of(entry.Key), entry => entry.Value);
        Dictionary<ItemId, int> stackSizes = StackSizesOf();
        return Inventory.OfDepot(holds, stackSizes, Inventory.DepotStacks(holds, stackSizes));
    }

    /// <summary>BR-A16: per drone port with fuel in its slot, what it burns: none where no drone refuels (issue #44).</summary>
    private IReadOnlyDictionary<BuildableId, FuelBurn> DroneFuelBurns()
    {
        Dictionary<string, DronePortDocument> ports = (DronePorts ?? []).ToDictionary(port => port.Id, StringComparer.Ordinal);
        if (ports.Count == 0)
        {
            return new Dictionary<BuildableId, FuelBurn>();
        }

        // There is one kind of drone port; every port of it knows the same fuels.
        DronePortDocument port = ports.Values.First();
        List<BuildableDocument> homes = [.. Buildables.Where(buildable => buildable.Drone is not null && ports.ContainsKey(buildable.ClassName))];
        Dictionary<BuildableId, ItemId> fuelInSlot = Buildables
            .Where(buildable => ports.ContainsKey(buildable.ClassName) && buildable.Burns is { Count: > 0 })
            .ToDictionary(buildable => BuildableId.Of(buildable.Id), buildable => ItemId.Of(buildable.Burns![0]));

        return DroneRefuelling.FuelBurns(
            homes.Select(home => new Drone(
                BuildableId.Of(home.Id),
                BuildableId.Of(home.Drone!.Paired),
                home.Drone.LatestTripSeconds is { } seconds ? new DroneRoute(home.Drone.DistanceMetres, seconds) : null)),
            fuelInSlot,
            new DroneTripCost(port.TripEnergyMegajoules, port.TripEnergyPerMetreMegajoules),
            fuel => port.Fuels.TryGetValue(fuel.Id, out decimal energy) ? energy : null);
    }
}