using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// A snapshot's pipe networks, indexed for the rules: which pieces touch, what feeds them and what they feed, how high
/// they run, and the rates the recipes and extractors give at their clock speeds. Heights are in metres.
/// </summary>
internal sealed class PipeWorld
{
    private const double CentimetresPerMetre = 100;

    /// <summary>How near a sign must stand to a network's pipes or buildings to name it, in metres.</summary>
    private const double SignReach = 25;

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

        // A building that puts fluid into a pipe piece, and a pipe piece that feeds a building's input: a pipe network's
        // hub isn't one, nor is any other logistics.
        Feeds = [.. snapshot.Connections.Where(connection => Pieces.ContainsKey(connection.To) && IsBuilding(connection.From))
            .Select(connection => (Pipe: connection.To, Building: connection.From)).Distinct()];
        Inputs = [.. snapshot.Connections.Where(connection => Pieces.ContainsKey(connection.From) && IsBuilding(connection.To))
            .Select(connection => (Pipe: connection.From, Building: connection.To)).Distinct()];
    }

    public SnapshotDocument Snapshot { get; }

    public ProbeCatalog Catalog { get; }

    public IReadOnlyDictionary<string, BuildableDocument> ById { get; }

    /// <summary>Every pipe, pump, valve, junction and fluid buffer, by id.</summary>
    public IReadOnlyDictionary<string, BuildableDocument> Pieces { get; }

    /// <summary>Per piece, the pieces it touches, both ways.</summary>
    public ILookup<string, string> Touching { get; }

    public IReadOnlyList<IReadOnlySet<string>> Networks { get; }

    /// <summary>Each building that puts fluid into a piece, with that piece: a fluid output.</summary>
    public IReadOnlyList<(string Pipe, string Building)> Feeds { get; }

    /// <summary>
    /// The pieces a fluid output feeds, as BR-A22 has it (asked 2026-11-24): a machine whose recipe makes a fluid, or
    /// any extractor or station. An all-purpose refinery on a solid recipe keeps an empty pipe on its fluid output.
    /// </summary>
    public IReadOnlySet<string> Fed => field ??= Feeds.Where(feed => IsFluidOutput(feed.Building)).Select(feed => feed.Pipe).ToHashSet(StringComparer.Ordinal);

    /// <summary>Each piece that feeds a building's input, with that building.</summary>
    public IReadOnlyList<(string Pipe, string Building)> Inputs { get; }

    public IReadOnlySet<string> Fluids { get; }

    public IReadOnlySet<string> Gases { get; }

    public static bool IsPump(BuildableDocument piece) => piece.ClassName is "Build_PipelinePump_C" or "Build_PipelinePumpMk2_C";

    public static bool IsValve(BuildableDocument piece) => piece.ClassName == "Build_Valve_C";

    public static bool IsMk2Pipe(BuildableDocument piece) => piece.ClassName.StartsWith("Build_PipelineMK2", StringComparison.Ordinal);

    /// <summary>A pipe with a curve: a segment, not a pump, valve, junction or buffer.</summary>
    public static bool IsSegment(BuildableDocument piece) => piece.Curve is { Count: > 0 };

    public int NetworkOf(string piece) => networkOf[piece];

    /// <summary>Whether a fluid output feeds the network a piece is in: some networks only a buffer or nothing feeds.</summary>
    public bool IsFed(string piece) => Networks[NetworkOf(piece)].Overlaps(Fed);

    /// <summary>The highest point of a piece: a segment's curve, or where a pump, junction or buffer stands.</summary>
    public static double TopOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve.Max(point => point.Location.Z) : piece.Position?.Z ?? 0) / CentimetresPerMetre;

    /// <summary>The lowest point of a piece.</summary>
    public static double BottomOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve.Min(point => point.Location.Z) : piece.Position?.Z ?? 0) / CentimetresPerMetre;

    /// <summary>How high a segment's end is beside a building: of its two ends, the nearer one.</summary>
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

    /// <summary>
    /// A height as the rules read it: above the lowest pipe end of a fluid output in the piece's network, where a head
    /// lift starts from. In a network no output feeds, the height in the world.
    /// </summary>
    public string Height(string piece, double metres)
    {
        IReadOnlySet<string> network = Networks[NetworkOf(piece)];
        List<double> outputs = [.. Feeds.Where(feed => network.Contains(feed.Pipe) && IsFluidOutput(feed.Building)).Select(feed => EndBeside(feed.Pipe, feed.Building))];
        return outputs.Count == 0
            ? FormattableString.Invariant($"{metres:0.0} m in the world")
            : FormattableString.Invariant($"{metres - outputs.Min():+0.0;-0.0;0.0} m");
    }

    /// <summary>Where a buildable stands, in metres, to find it in the game; a segment by its middle point.</summary>
    public string Where(string id)
    {
        BuildableDocument buildable = ById[id];
        PositionDocument? at = buildable.Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : buildable.Position;
        return at is null ? "(nowhere)" : FormattableString.Invariant($"({at.X / CentimetresPerMetre:0}, {at.Y / CentimetresPerMetre:0}, {at.Z / CentimetresPerMetre:0.0})");
    }

    /// <summary>
    /// The text of the sign nearest a network's pipes and the buildings on them, within <see cref="SignReach"/>: what the
    /// player called that build. Null when no sign stands that near.
    /// </summary>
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
            .Where(sign => sign.Metres <= SignReach)
            .OrderBy(sign => sign.Metres)
            .Select(sign => sign.Text)
            .FirstOrDefault();
        labels[network] = label;
        return label;
    }

    /// <summary>A building's or piece's in-game name, with its recipe for a machine.</summary>
    public string Describe(string id)
    {
        BuildableDocument buildable = ById[id];
        string name = Catalog.NameOf(buildable.ClassName);
        return buildable.Recipe is { } recipe ? $"{name} ({Catalog.NameOf(recipe)})" : name;
    }

    /// <summary>
    /// The pieces reached from <paramref name="start"/> along pipe links without passing <paramref name="avoid"/>:
    /// <paramref name="start"/> included, <paramref name="avoid"/> not.
    /// </summary>
    public HashSet<string> Side(string start, string avoid)
    {
        HashSet<string> seen = new(StringComparer.Ordinal) { avoid, start };
        List<string> side = [start];
        for (int next = 0; next < side.Count; next++)
        {
            side.AddRange(Touching[side[next]].Where(seen.Add));
        }

        return [.. side];
    }

    /// <summary>
    /// The fluid a network carries: the one most of it holds in the save, or else the one fluid its outputs put in, or
    /// else the one its inputs take. Null when none tells.
    /// </summary>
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

    /// <summary>Whether a building that feeds a pipe puts fluid into it (BR-A22): a machine making a fluid, any provider.</summary>
    public bool IsFluidOutput(string building) =>
        ById[building].Role == BuildableDocumentRole.Provider || FluidsPutOut(building).Any();

    /// <summary>
    /// How full a fluid buffer is, as a share of what it holds: from its stock in the save, against the Catalog's
    /// capacity. Null when either isn't known.
    /// </summary>
    public double? FillOf(BuildableDocument buffer)
    {
        StorageDocument? storage = Snapshot.Storages?.FirstOrDefault(candidate => candidate.Id == buffer.ClassName);
        return storage is { FluidCubicMetres: > 0 } && buffer.Stock is { } stock
            ? Math.Min(1, (double)(stock.Values.Sum() / storage.FluidCubicMetres))
            : null;
    }

    /// <summary>What a network's outputs put in per minute of the fluid it carries, at their clock speeds; 0 when not known.</summary>
    public double SupplyOf(IReadOnlySet<string> network) => FluidOf(network) is { } fluid
        ? Feeds.Where(feed => network.Contains(feed.Pipe)).Select(feed => feed.Building).Distinct()
            .Sum(building => OutputRates(building).GetValueOrDefault(fluid))
        : 0;

    /// <summary>The fluids a building can put out: its recipe's fluid outputs, or the fluid its extractor pumps.</summary>
    public IEnumerable<string> FluidsPutOut(string building) =>
        OutputRates(building).Keys.Where(Fluids.Contains);

    /// <summary>The fluids a building takes in: its recipe's fluid inputs, or a generator's fluid fuel and water.</summary>
    public IEnumerable<string> FluidsTaken(string building) =>
        InputRates(building).Keys.Where(Fluids.Contains);

    /// <summary>
    /// What a building puts out per minute at its clock speed: a machine's recipe outputs (times its production boost),
    /// an extractor's resource. Empty when that isn't known, as for a station.
    /// </summary>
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

    /// <summary>
    /// What a building takes per minute at its clock speed: a machine's recipe inputs, a generator's fuel and water. A
    /// generator with no fuel in its slot is taken to burn the first fuel the Catalog lists that its pipe can bring.
    /// </summary>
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

    /// <summary>The main product of a recipe: its first output (decided on "Which manual rules go into the first spec").</summary>
    public string? MainProductOf(string building) =>
        ById[building].Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made) ? made.Outputs[0].Item : null;

    private static Dictionary<string, double> PerMinute(IEnumerable<IngredientDocument> ingredients, decimal cycleSeconds, double factor) => ingredients
        .GroupBy(ingredient => ingredient.Item, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => (double)group.Sum(ingredient => ingredient.AmountPerCycle) * 60 / (double)cycleSeconds * factor, StringComparer.Ordinal);

    private bool IsBuilding(string id) => ById.TryGetValue(id, out BuildableDocument? buildable) && buildable.Role != BuildableDocumentRole.Logistics;

    private static double Distance(PositionDocument a, PositionDocument b) =>
        Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2) + Math.Pow(a.Z - b.Z, 2));
}
