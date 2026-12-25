using System.Text.Json;
using System.Text.Json.Serialization;

using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Snapshots;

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
    IReadOnlyList<string>? Gases = null,
    Wire.RailLayoutDocument? Rails = null,
    Contracts.VehiclePaths.VehiclePathLayoutDocument? VehiclePaths = null,
    DroneLayoutDocument? Drones = null)
{
    public const int CurrentVersion = 22;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static SnapshotDocument Create(SavedWorld saved, CatalogCopy catalog)
    {
        HashSet<string> used = [.. saved.Buildables.OfType<SavedMachine>().Select(machine => machine.Recipe).OfType<string>()];
        List<RecipeDocument> known = [.. catalog.Recipes.Where(recipe => used.Contains(recipe.Id)).Select(RecipeDocument.From)];
        HashSet<string> knownIds = [.. known.Select(recipe => recipe.Id)];

        HashSet<string> classes = [.. saved.Buildables.Select(buildable => buildable.ClassName), .. SavedDroneLayout.PortClassesOf(saved.Drones)];
        IReadOnlySet<string> drawn = saved.DrawnClasses;
        HashSet<string> nodes = [.. saved.Buildables.OfType<SavedProvider>().Select(provider => provider.Node).OfType<string>()];
        List<ResourceNodeDocument> nodesUsed = [.. catalog.ResourceNodes.Where(node => nodes.Contains(node.Name))
            .Select(node => new ResourceNodeDocument(node.Name, node.Resource, node.Purity))];
        List<GeneratorDocument> generators = [.. catalog.Generators.Where(generator => classes.Contains(generator.Id))
            .OrderBy(generator => generator.Id, StringComparer.Ordinal).Select(GeneratorDocument.From)];
        HashSet<string> items = ItemsUsed(saved, known, nodesUsed, generators);
        HashSet<string> fluids = [.. catalog.Items.Where(item => item.IsFluid).Select(item => item.Id)];
        HashSet<string> fuelsHeld = [.. saved.Buildables.SelectMany(buildable => buildable.Burns ?? new HashSet<string>()), .. SavedDroneLayout.FuelsOf(saved.Drones)];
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
            [.. catalog.Footprints.Where(footprint => drawn.Contains(footprint.Id)).OrderBy(footprint => footprint.Id, StringComparer.Ordinal)
                .Select(footprint => new FootprintDocument(footprint.Id, footprint.MinX, footprint.MinY, footprint.MaxX, footprint.MaxY,
                    [.. footprint.Volumes.Select(v => new VolumeDocument(
                        v.MinX, v.MinY, v.MinZ, v.MaxX, v.MaxY, v.MaxZ, v.RotationX, v.RotationY, v.RotationZ, v.RotationW, v.OffsetX, v.OffsetY, v.OffsetZ))]))],
            generators,
            dronePorts,
            [.. (catalog.Storages ?? []).Where(storage => classes.Contains(storage.Id)).OrderBy(storage => storage.Id, StringComparer.Ordinal)
                .Select(storage => new StorageDocument(storage.Id, storage.Slots, storage.FluidCubicMetres))],
            catalog.Items.Where(item => (held.Contains(item.Id) || items.Contains(item.Id)) && item.StackSize > 0)
                .ToDictionary(item => item.Id, item => item.StackSize, StringComparer.Ordinal),
            saved.DepotStock.Count > 0 ? saved.DepotStock : null,
            saved.PipeLinks.Count > 0 ? [.. saved.PipeLinks.Select(link => new PipeLinkDocument(link.A.Id, link.B.Id))] : null,
            [.. (catalog.Pumps ?? []).Where(pump => classes.Contains(pump.Id)).OrderBy(pump => pump.Id, StringComparer.Ordinal)
                .Select(pump => new PumpDocument(pump.Id, pump.DesignHeadLiftMetres))],
            [.. catalog.Items.Where(item => item.IsGas && items.Contains(item.Id)).Select(item => item.Id).Order(StringComparer.Ordinal)],
            SavedRailLayout.From(saved.Rails),
            SavedVehiclePathLayout.From(saved.VehiclePaths, catalog.Items),
            SavedDroneLayout.From(saved.Drones));
    }

    public ILookup<string, string> PipeNeighbours() =>
        (PipeLinks ?? []).SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) }).ToLookup(link => link.From, link => link.To, StringComparer.Ordinal);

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

    public static HashSet<string> ItemsHeld(SavedWorld saved) =>
    [
        .. saved.Buildables.SelectMany(buildable => buildable.Stock?.Keys ?? Enumerable.Empty<string>()),
        .. saved.DepotStock.Keys,
    ];

    public static HashSet<string> ItemsUsed(
        SavedWorld saved, IEnumerable<RecipeDocument> recipes, IEnumerable<ResourceNodeDocument> nodes, IEnumerable<GeneratorDocument> generators) =>
    [
        .. recipes.SelectMany(recipe => recipe.Inputs.Concat(recipe.Outputs)).Select(ingredient => ingredient.Item),
        .. saved.Buildables.OfType<SavedProvider>().Select(provider => provider.Resource).OfType<string>(),
        .. nodes.Select(node => node.Resource),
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
            2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19 or 20 or 21 => document with { Version = CurrentVersion },
            1 => document with { Version = CurrentVersion, Extractors = [], TransportTiers = [], ResourceNodes = [], Fluids = [] },
            _ => throw new NotSupportedException($"Snapshot document version {document.Version} is not supported"),
        };
    }

    public SnapshotCounts Counts() => new(
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Machine),
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Provider),
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Consumer),
        Buildables.Count(buildable => buildable.Role == BuildableDocumentRole.Logistics && buildable.Kind != LogisticsKind.PipeNetwork),
        Connections.Count);

    public FlowNetwork ToFlowNetwork() => WorldFlow.From(ToWorldGraph(), Fluids.Select(ItemId.Of));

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

        IReadOnlyDictionary<BuildableId, FuelBurn> droneFuelBurns = DroneFuelBurns();
        IReadOnlyDictionary<BuildableId, TruckStationRefuelling> refuelling = RefuellingAtTruckStations();
        Dictionary<string, BuildableId?> fuelBelts = (VehiclePaths?.Stations ?? [])
            .ToDictionary(station => station.Id, station => station.Fuel?.Belt is { } belt ? BuildableId.Of(belt) : null, StringComparer.Ordinal);
        return new WorldGraph(
            Buildables.Select(buildable => refuelling.TryGetValue(BuildableId.Of(buildable.Id), out TruckStationRefuelling? station)
                ? TruckStationOf(buildable, station, copied, fuelBelts.GetValueOrDefault(buildable.Id))
                : buildable.ToBuildable(copied, droneFuelBurns.GetValueOrDefault(BuildableId.Of(buildable.Id)), fuelBelts.GetValueOrDefault(buildable.Id))),
            Connections.Select(connection => new Connection(BuildableId.Of(connection.From), BuildableId.Of(connection.To), connection.FromPort, connection.ToPort)));
    }

    private static Buildable TruckStationOf(BuildableDocument buildable, TruckStationRefuelling refuelling, CopiedCatalog copied, BuildableId? fuelBelt)
    {
        if (buildable.Burns is { Count: > 0 })
        {
            return buildable.ToBuildable(copied, refuelling.Burn, fuelBelt);
        }

        return refuelling.FuelWithAnEmptySlot is { } fuel
            ? (buildable with { Burns = [fuel.Id] }).ToBuildable(copied, refuelling.Burn, fuelBelt)
            : buildable.ToBuildable(copied, fuelBelt: fuelBelt);
    }

    private Dictionary<ItemId, int> StackSizesOf() =>
        (StackSizes ?? new Dictionary<string, int>()).ToDictionary(entry => ItemId.Of(entry.Key), entry => entry.Value);

    private Inventory DepotOf(IReadOnlyDictionary<string, decimal> depot)
    {
        Dictionary<ItemId, decimal> holds = depot.ToDictionary(entry => ItemId.Of(entry.Key), entry => entry.Value);
        Dictionary<ItemId, int> stackSizes = StackSizesOf();
        return Inventory.OfDepot(holds, stackSizes, Inventory.DepotStacks(holds, stackSizes));
    }

    private IReadOnlyDictionary<BuildableId, TruckStationRefuelling> RefuellingAtTruckStations()
    {
        if (VehiclePaths is not { } paths || paths.Stations.Any(station => station.Records is null))
        {
            return new Dictionary<BuildableId, TruckStationRefuelling>();
        }

        VehiclePathLayout layout = DocumentToVehiclePathLayout.LayoutOf(paths);
        return Refuelling.OfTruckStations(layout.Stations, [.. layout.Vehicles]);
    }

    private IReadOnlyDictionary<BuildableId, FuelBurn> DroneFuelBurns()
    {
        Dictionary<string, DronePortDocument> ports = (DronePorts ?? []).ToDictionary(port => port.Id, StringComparer.Ordinal);
        if (ports.Count == 0)
        {
            return new Dictionary<BuildableId, FuelBurn>();
        }

        DronePortDocument port = ports.Values.First();
        Dictionary<BuildableId, ItemId> fuelInSlot = Buildables
            .Where(buildable => ports.ContainsKey(buildable.ClassName) && buildable.Burns is { Count: > 0 })
            .ToDictionary(buildable => BuildableId.Of(buildable.Id), buildable => ItemId.Of(buildable.Burns![0]));

        return Refuelling.OfDronePorts(
            RoutesFlown().Select(flown => new Drone(
                BuildableId.Of(flown.Home),
                BuildableId.Of(flown.Route.Paired),
                flown.Route.LatestTripSeconds is { } seconds ? new DroneRoute(flown.Route.DistanceMetres, seconds) : null)),
            fuelInSlot,
            new DroneTripCost(port.TripEnergyMegajoules, port.TripEnergyPerMetreMegajoules),
            fuel => port.Fuels.TryGetValue(fuel.Id, out decimal energy) ? energy : null);
    }

    private IEnumerable<(string Home, DroneRouteDocument Route)> RoutesFlown()
    {
        if (Drones is not { } drones)
        {
            return Buildables.Where(buildable => buildable.Drone is not null).Select(buildable => (buildable.Id, buildable.Drone!));
        }

        HashSet<string> homes = [.. drones.Drones.Select(drone => drone.Home)];
        homes.IntersectWith(Buildables.Select(buildable => buildable.Id));
        return drones.Ports.Where(port => port.Route is not null && homes.Contains(port.Id)).Select(port => (port.Id, port.Route!));
    }
}