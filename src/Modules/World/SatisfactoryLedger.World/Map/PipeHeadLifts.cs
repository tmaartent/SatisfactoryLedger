using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal static class PipeHeadLifts
{
    private const double CentimetresPerMetre = 100;

    public static IReadOnlyDictionary<string, double> ToSpare(SnapshotDocument snapshot)
    {
        if (snapshot.Pumps is null)
        {
            return new Dictionary<string, double>();
        }

        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        (List<PipePiece> pieces, List<FluidOutput> outputs) = Inputs(snapshot, byId);
        IReadOnlyDictionary<BuildableId, double> reaches = HeadLift.Reaches(
            pieces, (snapshot.PipeLinks ?? []).Select(link => (BuildableId.Of(link.A), BuildableId.Of(link.B))), outputs, HeadLiftAt.Max);
        return pieces.Where(piece => byId[piece.Id.Id].Curve is { Count: > 0 } && reaches.ContainsKey(piece.Id))
            .ToDictionary(piece => piece.Id.Id, piece => Math.Round(piece.Headroom(reaches[piece.Id]), 1), StringComparer.Ordinal);
    }

    /// <summary>
    /// What the head lift estimate reads from a snapshot (BR-A22): each pipe piece with its top, a pump's lift and whether
    /// it carries gas, and each fluid output at its pipe's end. The map and the design risks read it alike.
    /// </summary>
    public static (List<PipePiece> Pieces, List<FluidOutput> Outputs) Inputs(SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId)
    {
        Dictionary<string, decimal> lifts = (snapshot.Pumps ?? []).ToDictionary(pump => pump.Id, pump => pump.HeadLiftMetres, StringComparer.Ordinal);
        HashSet<string> carryingGas = CarryingGas(snapshot);
        List<PipePiece> pieces =
        [
            .. snapshot.Buildables.Where(buildable => buildable.IsPipePiece).Where(buildable => buildable.Curve is { Count: > 0 } || buildable.Position is not null)
                .Select(buildable => new PipePiece(
                    BuildableId.Of(buildable.Id),
                    TopOf(buildable),
                    buildable.PumpsInto is { } outlet && lifts.TryGetValue(buildable.ClassName, out decimal lift)
                        ? new PumpLift((double)lift, BuildableId.Of(outlet))
                        : null,
                    carryingGas.Contains(buildable.Id)))
        ];
        HashSet<string> pieceIds = [.. pieces.Select(piece => piece.Id.Id)];

        Func<BuildableDocument, bool> putsOutFluid = PutsOutFluid(snapshot);
        List<FluidOutput> outputs =
        [
            .. snapshot.Connections
                .Where(connection => pieceIds.Contains(connection.To)
                    && byId.TryGetValue(connection.From, out BuildableDocument? from) && putsOutFluid(from))
                .Select(connection => new FluidOutput(BuildableId.Of(connection.To), EndBeside(byId[connection.To], byId[connection.From].Position)))
        ];
        return (pieces, outputs);
    }

    private static Func<BuildableDocument, bool> PutsOutFluid(SnapshotDocument snapshot)
    {
        HashSet<string> fluids = [.. snapshot.Fluids];
        Dictionary<string, RecipeDocument> recipes = snapshot.Recipes.ToDictionary(recipe => recipe.Id, StringComparer.Ordinal);
        Dictionary<string, string> nodes = snapshot.ResourceNodes.ToDictionary(node => node.Name, node => node.Resource, StringComparer.Ordinal);
        return building => building.Role switch
        {
            BuildableDocumentRole.Machine => building.Recipe is { } recipe && recipes.TryGetValue(recipe, out RecipeDocument? made)
                && made.Outputs.Any(output => fluids.Contains(output.Item)),
            BuildableDocumentRole.Provider when (building.Resource ?? (building.Node is { } node ? nodes.GetValueOrDefault(node) : null)) is { } resource =>
                fluids.Contains(resource),
            BuildableDocumentRole.Provider => true,
            _ => false,
        };
    }

    public static HashSet<string> CarryingGas(SnapshotDocument snapshot)
    {
        HashSet<string> gases = [.. snapshot.Gases ?? []];
        HashSet<string> holdingGas = [.. snapshot.Buildables.Where(piece => piece.Contents?.Keys.Any(gases.Contains) == true).Select(piece => piece.Id)];
        return [.. snapshot.PipeNetworks().Where(network => network.Overlaps(holdingGas)).SelectMany(network => network)];
    }

    private static double TopOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve.Max(point => point.Location.Z) : piece.Position!.Z) / CentimetresPerMetre;

    public static double EndBeside(BuildableDocument pipe, PositionDocument? building)
    {
        if (pipe.Curve is not { Count: > 0 } curve)
        {
            return pipe.Position!.Z / CentimetresPerMetre;
        }

        PositionDocument first = curve[0].Location;
        PositionDocument last = curve[^1].Location;
        return (building is null || Distance(first, building) <= Distance(last, building) ? first.Z : last.Z) / CentimetresPerMetre;
    }

    private static double Distance(PositionDocument a, PositionDocument b) =>
        Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2) + Math.Pow(a.Z - b.Z, 2));
}
