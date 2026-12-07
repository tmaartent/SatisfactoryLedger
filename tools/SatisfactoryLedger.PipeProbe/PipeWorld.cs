using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

internal sealed class PipeWorld
{
    public const double CentimetresPerMetre = 100;

    public const double SecondsPerMinute = 60;

    private const double SignReachMetres = 25;

    private readonly Dictionary<string, RecipeDocument> recipes;
    private readonly Dictionary<string, ExtractorDocument> extractors;
    private readonly Dictionary<string, ResourceNodeDocument> nodes;
    private readonly Dictionary<string, GeneratorDocument> generators;
    private readonly Dictionary<string, int> networkOf = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<SavedSign> signs;
    private readonly Dictionary<int, string?> labels = [];

    public PipeWorld(SnapshotDocument snapshot, ProbeCatalog catalog, IReadOnlyList<SavedSign> signs)
    {
        this.signs = signs;
        Snapshot = snapshot;
        Catalog = catalog;
        ById = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        Pieces = snapshot.Buildables.Where(buildable => buildable.IsPipePiece).ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        Touching = snapshot.PipeNeighbours();
        Networks = snapshot.PipeNetworks();
        for (int index = 0; index < Networks.Count; index++)
        {
            foreach (string piece in Networks[index])
            {
                networkOf[piece] = index;
            }
        }

        recipes = snapshot.Recipes.ToDictionary(recipe => recipe.Id, StringComparer.Ordinal);
        extractors = snapshot.Extractors.ToDictionary(extractor => extractor.Id, StringComparer.Ordinal);
        nodes = snapshot.ResourceNodes.ToDictionary(node => node.Name, StringComparer.Ordinal);
        generators = (snapshot.Generators ?? []).ToDictionary(generator => generator.Id, StringComparer.Ordinal);
        Fluids = snapshot.Fluids.ToHashSet(StringComparer.Ordinal);
        Gases = (snapshot.Gases ?? []).ToHashSet(StringComparer.Ordinal);

        Feeds = [.. snapshot.Connections.Where(connection => Pieces.ContainsKey(connection.To) && IsBuilding(connection.From))
            .Select(connection => (Pipe: connection.To, Building: connection.From)).Distinct()];
        Inputs = [.. snapshot.Connections.Where(connection => Pieces.ContainsKey(connection.From) && IsBuilding(connection.To))
            .Select(connection => (Pipe: connection.From, Building: connection.To)).Distinct()];
    }

    public SnapshotDocument Snapshot { get; }

    public ProbeCatalog Catalog { get; }

    public IReadOnlyDictionary<string, BuildableDocument> ById { get; }

    public IReadOnlyDictionary<string, BuildableDocument> Pieces { get; }

    public ILookup<string, string> Touching { get; }

    public IReadOnlyList<IReadOnlySet<string>> Networks { get; }

    public IReadOnlyList<(string Pipe, string Building)> Feeds { get; }

    public IReadOnlySet<string> Fed => field ??= Feeds.Where(feed => IsFluidOutput(feed.Building)).Select(feed => feed.Pipe).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<(string Pipe, string Building)> Inputs { get; }

    public IReadOnlySet<string> Fluids { get; }

    public IReadOnlySet<string> Gases { get; }

    public static bool IsPump(BuildableDocument piece) => piece.ClassName is "Build_PipelinePump_C" or "Build_PipelinePumpMk2_C";

    public static bool IsValve(BuildableDocument piece) => piece.ClassName == "Build_Valve_C";

    public static bool IsMk2Pipe(BuildableDocument piece) => piece.ClassName.StartsWith("Build_PipelineMK2", StringComparison.Ordinal);

    public static bool IsSegment(BuildableDocument piece) => piece.Curve is { Count: > 0 };

    public int NetworkOf(string piece) => networkOf[piece];

    public bool IsFed(string piece) => Networks[NetworkOf(piece)].Overlaps(Fed);

    public static double TopOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve.Max(point => point.Location.Z) : piece.Position?.Z ?? 0) / CentimetresPerMetre;

    public static double BottomOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve.Min(point => point.Location.Z) : piece.Position?.Z ?? 0) / CentimetresPerMetre;

    public double EndBeside(string pipe, string building)
    {
        BuildableDocument piece = Pieces[pipe];
        PositionDocument? at = ById[building].Position;
        if (piece.Curve is not { Count: > 0 } curve || at is null)
        {
            return TopOf(piece);
        }

        PositionDocument first = curve[0].Location;
        PositionDocument last = curve[^1].Location;
        return (Distance(first, at) <= Distance(last, at) ? first.Z : last.Z) / CentimetresPerMetre;
    }

    public string Height(string piece, double metres)
    {
        IReadOnlySet<string> network = Networks[NetworkOf(piece)];
        List<double> outputs = [.. Feeds.Where(feed => network.Contains(feed.Pipe) && IsFluidOutput(feed.Building)).Select(feed => EndBeside(feed.Pipe, feed.Building))];
        return outputs.Count == 0
            ? FormattableString.Invariant($"{metres:0.0} m in the world")
            : FormattableString.Invariant($"{metres - outputs.Min():+0.0;-0.0;0.0} m");
    }

    public string Where(string id)
    {
        BuildableDocument buildable = ById[id];
        PositionDocument? at = buildable.Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : buildable.Position;
        return at is null ? "(nowhere)" : FormattableString.Invariant($"({at.X / CentimetresPerMetre:0}, {at.Y / CentimetresPerMetre:0}, {at.Z / CentimetresPerMetre:0.0})");
    }

    public string? LabelOf(int network)
    {
        if (labels.TryGetValue(network, out string? known))
        {
            return known;
        }

        IReadOnlySet<string> pieces = Networks[network];
        List<PositionDocument> points =
        [
            .. pieces.SelectMany(id => Pieces[id].Curve is { Count: > 0 } curve
                ? curve.Select(point => point.Location)
                : Pieces[id].Position is { } at ? [at] : []),
            .. Feeds.Concat(Inputs).Where(link => pieces.Contains(link.Pipe)).Select(link => ById[link.Building].Position).OfType<PositionDocument>(),
        ];
        string? label = signs
            .Select(sign => (sign.Text, Metres: points.Count == 0 ? double.MaxValue : points.Min(point => Math.Sqrt(
                Math.Pow(point.X - sign.Position.X, 2) + Math.Pow(point.Y - sign.Position.Y, 2) + Math.Pow(point.Z - sign.Position.Z, 2)) / CentimetresPerMetre)))
            .Where(sign => sign.Metres <= SignReachMetres)
            .OrderBy(sign => sign.Metres)
            .Select(sign => sign.Text)
            .FirstOrDefault();
        labels[network] = label;
        return label;
    }

    public string Describe(string id)
    {
        BuildableDocument buildable = ById[id];
        string name = Catalog.NameOf(buildable.ClassName);
        return buildable.Recipe is { } recipe ? $"{name} ({Catalog.NameOf(recipe)})" : name;
    }

    public HashSet<string> ReachedWithoutPassing(string start, string avoid)
    {
        HashSet<string> seen = new(StringComparer.Ordinal) { avoid, start };
        List<string> side = [start];
        for (int next = 0; next < side.Count; next++)
        {
            side.AddRange(Touching[side[next]].Where(seen.Add));
        }

        return [.. side];
    }

    public string? FluidOf(IReadOnlySet<string> network)
    {
        Dictionary<string, decimal> held = new(StringComparer.Ordinal);
        foreach (BuildableDocument piece in network.Select(id => Pieces[id]))
        {
            foreach ((string item, decimal amount) in piece.Contents ?? new Dictionary<string, decimal>())
            {
                held[item] = held.GetValueOrDefault(item) + amount;
            }
        }

        if (held.Count > 0)
        {
            return held.MaxBy(entry => entry.Value).Key;
        }

        List<string> put = [.. Feeds.Where(feed => network.Contains(feed.Pipe)).SelectMany(feed => FluidsPutOut(feed.Building)).Distinct()];
        if (put.Count == 1)
        {
            return put[0];
        }

        List<string> taken = [.. Inputs.Where(input => network.Contains(input.Pipe)).SelectMany(input => FluidsTaken(input.Building)).Distinct()];
        return taken.Count == 1 ? taken[0] : null;
    }

    public bool IsFluidOutput(string building) =>
        ById[building].Role == BuildableDocumentRole.Provider || FluidsPutOut(building).Any();

    public double? FillOf(BuildableDocument buffer)
    {
        StorageDocument? storage = Snapshot.Storages?.FirstOrDefault(candidate => candidate.Id == buffer.ClassName);
        return storage is { FluidCubicMetres: > 0 } && buffer.Stock is { } stock
            ? Math.Min(1, (double)(stock.Values.Sum() / storage.FluidCubicMetres))
            : null;
    }

    public double SupplyOf(IReadOnlySet<string> network) => FluidOf(network) is { } fluid
        ? Feeds.Where(feed => network.Contains(feed.Pipe)).Select(feed => feed.Building).Distinct()
            .Sum(building => OutputRates(building).GetValueOrDefault(fluid))
        : 0;

    public IEnumerable<string> FluidsPutOut(string building) =>
        OutputRates(building).Keys.Where(Fluids.Contains);

    public IEnumerable<string> FluidsTaken(string building) =>
        InputRates(building).Keys.Where(Fluids.Contains);

    public IReadOnlyDictionary<string, double> OutputRates(string building)
    {
        BuildableDocument found = ById[building];
        double clock = (double)(found.ClockPercent ?? 100) / 100;
        if (found.Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made))
        {
            return PerMinute(made.Outputs, made.CycleSeconds, clock * (double)(found.ProductionBoost ?? 1));
        }

        if (found.Role == BuildableDocumentRole.Provider && extractors.TryGetValue(found.ClassName, out ExtractorDocument? extractor))
        {
            (string? resource, double purity) = found.Resource is { } fixedResource
                ? (fixedResource, 1)
                : found.Node is { } node && nodes.TryGetValue(node, out ResourceNodeDocument? onNode)
                    ? (onNode.Resource, onNode.Purity switch { "impure" => 0.5, "pure" => 2, _ => 1 })
                    : (null, 1);
            return resource is null
                ? new Dictionary<string, double>()
                : new Dictionary<string, double> { [resource] = (double)extractor.AmountPerCycle * 60 / (double)extractor.CycleSeconds * purity * clock };
        }

        return new Dictionary<string, double>();
    }

    public IReadOnlyDictionary<string, double> InputRates(string building)
    {
        BuildableDocument found = ById[building];
        double clock = (double)(found.ClockPercent ?? 100) / 100;
        if (found.Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made))
        {
            return PerMinute(made.Inputs, made.CycleSeconds, clock);
        }

        if (!generators.TryGetValue(found.ClassName, out GeneratorDocument? generator))
        {
            return new Dictionary<string, double>();
        }

        GeneratorFuelDocument? fuel = generator.Fuels.FirstOrDefault(candidate => candidate.Fuel == found.Fuel)
            ?? generator.Fuels.FirstOrDefault(candidate => Fluids.Contains(candidate.Fuel));
        Dictionary<string, double> takes = new(StringComparer.Ordinal);
        if (fuel is not null)
        {
            takes[fuel.Fuel] = (double)(generator.PowerMegawatts / fuel.EnergyMegajoules) * 60 * clock;
            if (fuel.Supplemental is { } water && generator.SupplementalLitresPerMegajoule > 0)
            {
                takes[water] = (double)(generator.PowerMegawatts * generator.SupplementalLitresPerMegajoule) * 60 / 1000 * clock;
            }
        }

        return takes;
    }

    public string? MainProductOf(string building) =>
        ById[building].Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made) ? made.Outputs[0].Item : null;

    private static Dictionary<string, double> PerMinute(IEnumerable<IngredientDocument> ingredients, decimal cycleSeconds, double factor) => ingredients
        .GroupBy(ingredient => ingredient.Item, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => (double)group.Sum(ingredient => ingredient.AmountPerCycle) * 60 / (double)cycleSeconds * factor, StringComparer.Ordinal);

    private bool IsBuilding(string id) => ById.TryGetValue(id, out BuildableDocument? buildable) && buildable.Role != BuildableDocumentRole.Logistics;

    private static double Distance(PositionDocument a, PositionDocument b) =>
        Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2) + Math.Pow(a.Z - b.Z, 2));
}
