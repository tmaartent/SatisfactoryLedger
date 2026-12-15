using System.Diagnostics;

using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Domain.Arrangement;

namespace SatisfactoryLedger.World.Simulation;

public static class ArrangementDocuments
{
    public static ArrangementProposalDocument Solve(ArrangementProblemDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        var problem = new ArrangementProblem(
            [.. document.Factories.Select(factory => new ArrangedFactory(factory.Id, Rectangle(factory.Now)))],
            [.. document.Fixed.Select(place => new FixedPlace(place.Id, Rectangle(place.Space), place.Blocks))],
            [.. document.Links.Select(link => new ArrangementLink(link.From, link.To, link.Belts, link.WeightPercent, link.Pipes))],
            Rectangle(document.Area),
            document.GapX,
            document.GapY,
            document.Together);

        var watch = Stopwatch.StartNew();
        TimeSpan solverTime = TimeSpan.FromSeconds(document.Seconds);
        using var timeUp = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeUp.CancelAfter(solverTime);
        Dictionary<(string From, string To), IReadOnlyList<BeltLoadDocument>> loads = [];
        foreach (ArrangementLinkDocument link in document.Links.Where(link => link.Loads is not null))
        {
            loads.TryAdd((link.From, link.To), link.Loads!);
        }

        List<IReadOnlyDictionary<string, GridRectangle>> tried = [];
        (ArrangementProposal Proposal, BeltRouting? Routing, List<SupplyLeg>? Legs)? best = null;
        for (int seed = 0; seed < PlacementSeeds && !(best is not null && timeUp.IsCancellationRequested); seed++)
        {
            TimeSpan left = solverTime - watch.Elapsed;
            TimeSpan search = document.Floor is null ? left : left / 2;
            ArrangementProposal placed = ArrangementSolver.Solve(problem, search > TimeSpan.Zero ? search : TimeSpan.Zero, tried, seed, timeUp.Token);
            if (placed.Status is ArrangementStatus.NotFound or ArrangementStatus.NoneExists)
            {
                best ??= (placed, null, null);
                break;
            }

            tried.Add(placed.Places);
            (BeltRouting? routed, List<SupplyLeg>? routedLegs) = Route(document, problem, placed, timeUp.Token);
            if (best is not { } kept
                || (BeltsAndPipesLeftOver(routed), LastResortCrossingsOf(routed), placed.Cost).CompareTo((BeltsAndPipesLeftOver(kept.Routing), LastResortCrossingsOf(kept.Routing), kept.Proposal.Cost)) < 0)
            {
                best = (placed, routed, routedLegs);
            }

            if (BeltsAndPipesLeftOver(routed) == 0 && LastResortCrossingsOf(routed) == 0)
            {
                break;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        (ArrangementProposal proposal, BeltRouting? routing, List<SupplyLeg>? legs) = best!.Value;

        BeltLoadDocument? LoadOf(RoutedBelt belt) => legs is not null
            ? legs.ElementAtOrDefault(belt.Index) is { } leg ? new BeltLoadDocument(leg.Item, leg.PerMinute, leg.Pipe, leg.Injection, leg.Overflow) : null
            : loads.GetValueOrDefault((belt.From, belt.To))?.Where(load => load.Pipe == belt.Pipe).ElementAtOrDefault(belt.Index);
        return new ArrangementProposalDocument(
            proposal.Places.ToDictionary(place => place.Key, place => new GridRectangleDocument(place.Value.X, place.Value.Y, place.Value.Width, place.Value.Depth)),
            proposal.Cost,
            proposal.CostNow,
            proposal.Status switch
            {
                ArrangementStatus.Optimal => ArrangementQuality.Optimal,
                ArrangementStatus.Feasible => ArrangementQuality.Feasible,
                _ => ArrangementQuality.NotFound,
            },
            watch.Elapsed,
            routing?.Belts.Select(belt => new RoutedBeltDocument(
                belt.From,
                belt.To,
                [.. belt.Corners.Select(corner => new FloorSquareDocument(corner.X, corner.Y))],
                belt.LeavesFloor,
                belt.Pipe,
                belt.Levels,
                [.. belt.Lifts.Select(lift => new FloorSquareDocument(lift.X, lift.Y))],
                belt.Index,
                LoadOf(belt),
                belt.StartsOnBelt,
                belt.EndsOnBelt,
                [.. belt.LastResortCrossings.Select(square => new FloorSquareDocument(square.X, square.Y))])).ToList(),
            routing?.Unrouted.Select(link => new ArrangementLinkDocument(link.From, link.To, link.Belts, link.WeightPercent, link.Pipes)).ToList(),
            Math.Max(tried.Count, 1),
            proposal.Status switch
            {
                ArrangementStatus.NotFound => FormattableString.Invariant($"No layout was found within the solver time of {document.Seconds} s. Ask again with more time or a smaller area."),
                ArrangementStatus.NoneExists => "No layout exists: the factories don't fit in the area with these gaps. Ask again with a larger area or smaller gaps.",
                _ => null,
            });
    }

    private const int PlacementSeeds = 3;

    private static int BeltsAndPipesLeftOver(BeltRouting? routing) => routing?.Unrouted.Sum(link => link.BeltsAndPipes) ?? 0;

    private static int LastResortCrossingsOf(BeltRouting? routing) => routing?.LastResortCrossings ?? 0;

    private static (BeltRouting? Routing, List<SupplyLeg>? Legs) Route(
        ArrangementProblemDocument document, ArrangementProblem problem, ArrangementProposal proposal, CancellationToken timeUp)
    {
        if (document.Floor is not { } floorDocument || proposal.Status is ArrangementStatus.NotFound or ArrangementStatus.NoneExists)
        {
            return (null, null);
        }

        var floor = new BeltFloor(floorDocument.SquaresPerPlotX, floorDocument.SquaresPerPlotY, floorDocument.RoadSquaresX, floorDocument.RoadSquaresY, floorDocument.Levels);
        Dictionary<string, GridRectangle> spots = (document.Spots ?? []).ToDictionary(spot => spot.Id, spot => Rectangle(spot.Squares));
        Dictionary<string, GridRectangle> entries = (document.Spots ?? [])
            .Where(spot => spot.Entry is not null)
            .ToDictionary(spot => spot.Id, spot => Rectangle(spot.Entry!));
        if (document.Supplies is { } supplies)
        {
            Dictionary<string, GridRectangle> ends = new(spots);
            foreach ((string id, GridRectangle place) in proposal.Places)
            {
                ends[id] = floor.SquaresUnder(place);
            }

            List<SupplyLeg> legs = Lines(supplies, ends);
            return (BeltRouter.RouteLines(floor, problem.Area, proposal.Places, legs, spots, entries, timeUp), legs);
        }

        return (BeltRouter.Route(floor, problem.Area, proposal.Places, problem.Links, spots, entries, timeUp), null);
    }

    private static List<SupplyLeg> Lines(IReadOnlyList<ItemSupplyDocument> supplies, IReadOnlyDictionary<string, GridRectangle> ends)
    {
        List<SupplyLeg> legs = [];
        foreach (ItemSupplyDocument supply in supplies)
        {
            int before = legs.Count;
            legs.AddRange(SupplyLines.Plan(
                new ItemSupply(
                    supply.Item,
                    supply.Pipe,
                    supply.Capacity,
                    [.. supply.Sources.Select(source => new SupplyEnd(source.Id, source.PerMinute))],
                    [.. supply.Consumers.Select(consumer => new SupplyEnd(consumer.Id, consumer.PerMinute))]),
                ends).Select(leg => leg with { Onto = leg.Onto + before, Off = leg.Off + before }));
        }

        return legs;
    }

    private static GridRectangle Rectangle(GridRectangleDocument rectangle) => new(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Depth);
}
