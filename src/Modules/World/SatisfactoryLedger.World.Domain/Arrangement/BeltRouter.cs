namespace SatisfactoryLedger.World.Domain.Arrangement;

public static class BeltRouter
{
    private const int RoutingAttempts = 8;

    public static BeltRouting Route(
        BeltFloor floor,
        GridRectangle area,
        IReadOnlyDictionary<string, GridRectangle> places,
        IReadOnlyList<ArrangementLink> links,
        IReadOnlyDictionary<string, GridRectangle> spots,
        IReadOnlyDictionary<string, GridRectangle>? entries = null,
        CancellationToken timeUp = default)
    {
        ArgumentNullException.ThrowIfNull(links);
        List<Job> jobs = [];
        foreach ((ArrangementLink link, int number) in links.Select((link, number) => (link, number)))
        {
            jobs.AddRange(Enumerable.Range(0, link.Belts).Select(index => new Job(link, number, Pipe: false, index)));
            jobs.AddRange(Enumerable.Range(0, link.Pipes).Select(index => new Job(link, number, Pipe: true, index)));
        }

        return Lay(floor, area, places, spots, entries, jobs, timeUp);
    }

    public static BeltRouting RouteLines(
        BeltFloor floor,
        GridRectangle area,
        IReadOnlyDictionary<string, GridRectangle> places,
        IReadOnlyList<SupplyLeg> legs,
        IReadOnlyDictionary<string, GridRectangle> spots,
        IReadOnlyDictionary<string, GridRectangle>? entries = null,
        CancellationToken timeUp = default)
    {
        ArgumentNullException.ThrowIfNull(legs);
        return Lay(floor, area, places, spots, entries, [.. legs.Select((leg, number) => new Job(
            new ArrangementLink(leg.From, leg.To, leg.Pipe ? 0 : 1, Pipes: leg.Pipe ? 1 : 0), number, leg.Pipe, number, leg.Onto, leg.Off))], timeUp);
    }

    private static BeltRouting Lay(
        BeltFloor floor,
        GridRectangle area,
        IReadOnlyDictionary<string, GridRectangle> places,
        IReadOnlyDictionary<string, GridRectangle> spots,
        IReadOnlyDictionary<string, GridRectangle>? entries,
        List<Job> jobs,
        CancellationToken timeUp)
    {
        ArgumentNullException.ThrowIfNull(floor);
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(spots);
        GridRectangle squares = floor.SquaresOf(area);

        GridRectangle OnBoard(GridRectangle at) => new(at.X - squares.X, at.Y - squares.Y, at.Width, at.Depth);
        var empty = new Board(squares.Width, squares.Depth, floor.Levels);
        Dictionary<string, End> ends = places.ToDictionary(place => place.Key, place => new End(OnBoard(floor.SquaresUnder(place.Value)), Outside: false, Lift: LiftSpan.Up));
        foreach ((string id, GridRectangle spot) in spots)
        {
            ends.TryAdd(id, entries?.GetValueOrDefault(id) is { } entry ? empty.EdgeAt(OnBoard(entry)) : empty.EndAt(OnBoard(spot)));
        }

        IEnumerable<int> Before(int job) =>
            new[] { jobs[job].Onto, jobs[job].Off }.OfType<int>()
                .Concat(jobs[job].Off is int off ? Enumerable.Range(0, job).Where(other => jobs[other].Onto == off) : [])
                .Where(other => other < job);
        int[] depth = new int[jobs.Count];
        for (int job = 0; job < jobs.Count; job++)
        {
            depth[job] = Before(job).Select(other => depth[other] + 1).DefaultIfEmpty(0).Max();
        }

        List<int> routable = [.. Enumerable.Range(0, jobs.Count)
            .Where(job => ends.ContainsKey(jobs[job].Link.From) && ends.ContainsKey(jobs[job].Link.To))
            .OrderBy(job => depth[job])
            .ThenBy(job => TwiceTheDistance(ends[jobs[job].Link.From].Space, ends[jobs[job].Link.To].Space))];
        int[] failed = new int[jobs.Count];

        int[] fellBack = new int[jobs.Count];
        HashSet<int> routableJobs = [.. routable];
        IEnumerable<int> Joined(int job) => Before(job).Where(routableJobs.Contains);
        BeltRouting? best = null;
        int bestFallbacks = 0;
        for (int attempt = 0; attempt < RoutingAttempts && !(best is not null && timeUp.IsCancellationRequested); attempt++)
        {
            var board = new Board(squares.Width, squares.Depth, floor.Levels);
            List<RoutedBelt> belts = [];
            Dictionary<int, (List<int> Squares, List<int> Levels)> laid = [];

            Dictionary<int, int?> merged = [];
            List<int> unrouted = [];
            List<int> fallbacks = [];

            List<int> crossing = [];

            List<int> order = [];
            HashSet<int> placed = [];
            void Front(int job)
            {
                if (placed.Contains(job))
                {
                    return;
                }

                foreach (int other in Joined(job))
                {
                    Front(other);
                }

                placed.Add(job);
                order.Add(job);
            }

            foreach (int job in routable.Where(job => fellBack[job] > 0).OrderByDescending(job => fellBack[job]).ToList())
            {
                Front(job);
            }

            order.AddRange(routable.OrderBy(job => depth[job]).ThenByDescending(job => failed[job]).Where(job => !placed.Contains(job)));

            End? SplitterOn(int off, (List<int> Squares, List<int> Levels) belt)
            {
                List<int?> mergers = [.. merged.Where(top => jobs[top.Key].Onto == off).Select(top => top.Value)];
                return mergers.Contains(null) ? null : board.JointsOn(belt, after: mergers.Select(square => belt.Squares.IndexOf(square!.Value)).DefaultIfEmpty(0).Max());
            }

            LayAll(order, lastResort: false);
            if (unrouted.Count > 0)
            {
                List<int> again = [.. unrouted];
                unrouted.Clear();
                LayAll(again, lastResort: true);
            }

            void LayAll(List<int> lay, bool lastResort)
            {
                HashSet<(int Link, bool Pipe)> stopped = [];
                foreach (int index in lay)
                {
                    Job job = jobs[index];
                    if (stopped.Contains((job.Number, job.Pipe)) || timeUp.IsCancellationRequested)
                    {
                        unrouted.Add(index);
                        continue;
                    }

                    (End from, End to) = (ends[job.Link.From], ends[job.Link.To]);
                    End? splitter = job.Off is int off && laid.TryGetValue(off, out var top) ? SplitterOn(off, top) : null;
                    End? merger = job.Onto is int onto && laid.TryGetValue(onto, out var under) ? board.JointsOn(under) : null;
                    (List<int> Squares, List<int> Levels, List<int> Crossed)? way = board.Find(splitter ?? from, merger ?? to, job.Pipe, lastResort);
                    if (way is null && (splitter ?? merger) is not null)
                    {
                        (splitter, merger) = (null, null);
                        way = board.Find(from, to, job.Pipe, lastResort);
                    }

                    if (way is not { } found)
                    {
                        stopped.Add((job.Number, job.Pipe));
                        unrouted.Add(index);
                        continue;
                    }

                    laid[index] = (found.Squares, found.Levels);
                    if (job.Onto is not null)
                    {
                        merged[index] = merger is null ? null : found.Squares[^1];
                    }

                    if ((job.Onto is not null && merger is null) || (job.Off is not null && splitter is null))
                    {
                        fallbacks.Add(index);
                    }

                    if (found.Crossed.Count > 0)
                    {
                        crossing.Add(index);
                    }

                    FloorSquare OnFloor((int X, int Y) at) => new(at.X + squares.X, at.Y + squares.Y);
                    (List<(int X, int Y)> corners, List<int> levels) = Runs(found.Squares, found.Levels, board.Width);
                    belts.Add(new RoutedBelt(
                        job.Link.From,
                        job.Link.To,
                        [.. corners.Select(OnFloor)],
                        LeavesFloor: (splitter is null && (from.Outside || from.Leaves)) || (merger is null && (to.Outside || to.Leaves)),
                        job.Pipe,
                        levels,
                        job.Index,
                        [.. found.Crossed.Select(square => OnFloor((square % board.Width, square / board.Width)))],
                        StartsOnBelt: splitter is not null,
                        EndsOnBelt: merger is not null));
                }
            }

            List<ArrangementLink> leftOver = [.. unrouted
                .GroupBy(job => jobs[job].Number)
                .Select(link => jobs[link.First()].Link with { Belts = link.Count(job => !jobs[job].Pipe), Pipes = link.Count(job => jobs[job].Pipe) })];
            var routing = new BeltRouting(belts, leftOver);

            if (best is null
                || (LeftOver(routing), routing.LastResortCrossings, fallbacks.Count).CompareTo((LeftOver(best), best.LastResortCrossings, bestFallbacks)) < 0)
            {
                (best, bestFallbacks) = (routing, fallbacks.Count);
            }

            if (unrouted.Count == 0 && crossing.Count == 0 && fallbacks.Count == 0)
            {
                break;
            }

            foreach (int index in unrouted.Concat(crossing))
            {
                failed[index]++;
            }

            foreach (int index in fallbacks)
            {
                fellBack[index]++;
            }
        }

        return best!;
    }

    private sealed record Job(ArrangementLink Link, int Number, bool Pipe, int Index, int? Onto = null, int? Off = null);

    private static int LeftOver(BeltRouting routing) => routing.Unrouted.Sum(link => link.BeltsAndPipes);

    private static long TwiceTheDistance(GridRectangle a, GridRectangle b) =>
        Math.Abs(a.DoubleCentreX - b.DoubleCentreX) + Math.Abs(a.DoubleCentreY - b.DoubleCentreY);

    private static (List<(int X, int Y)> Corners, List<int> Levels) Runs(List<int> path, List<int> crossings, int width)
    {
        List<(int X, int Y)> corners = [(path[0] % width, path[0] / width)];
        List<int> levels = [crossings[0]];
        for (int i = 1; i < path.Count - 1; i++)
        {
            if (path[i] - path[i - 1] != path[i + 1] - path[i])
            {
                corners.Add((path[i] % width, path[i] / width));
                levels.Add(crossings[i]);
            }
        }

        corners.Add((path[^1] % width, path[^1] / width));
        return (corners, levels);
    }
}

file sealed class Board(int width, int depth, int levels)
{

    private const long LastResortCross = 1L << 50;
    private const long Step = 1L << 32;
    private const long Turn = 1L << 16;
    private const long Cross = 2L << 16;
    private const long Ramp = 2L << 16;
    private const long LiftUp = 8L << 16;
    private const long High = 1;

    private static readonly Side[] Compass = [Side.South, Side.East, Side.North, Side.West];
    private static readonly (int X, int Y)[] Offsets = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    private readonly int[] stacked = new int[width * depth];

    private readonly List<bool> pipes = [];

    private readonly bool[] taken = new bool[width * depth * levels];

    private readonly List<int>?[] eastSides = new List<int>?[width * depth];
    private readonly List<int>?[] northSides = new List<int>?[width * depth];
    private int laid;

    public int Width => width;

    public End EndAt(GridRectangle space)
    {
        int x0 = Math.Max(0, space.X);
        int y0 = Math.Max(0, space.Y);
        int x1 = Math.Min(width, space.X + space.Width);
        int y1 = Math.Min(depth, space.Y + space.Depth);
        return x0 < x1 && y0 < y1
            ? new End(new GridRectangle(x0, y0, x1 - x0, y1 - y0), Outside: false, Lift: LiftSpan.Down)
            : new End(space, Outside: true);
    }

    public End EdgeAt(GridRectangle entry)
    {
        static int Clamp(int value, int size) => Math.Clamp(value, 0, size - 1);
        (int x0, int y0) = (Clamp(entry.X, width), Clamp(entry.Y, depth));
        (int x1, int y1) = (Clamp(entry.X + entry.Width - 1, width), Clamp(entry.Y + entry.Depth - 1, depth));
        return new End(new GridRectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Outside: false, Leaves: true);
    }

    public (List<int> Squares, List<int> Levels, List<int> Crossed)? Find(End from, End to, bool pipe, bool lastResort)
    {
        if (Search(from, to, pipe, levelled: false, lastResort) is not { } way)
        {
            return null;
        }

        if ((Levelled(way, from, to) ?? Search(from, to, pipe, levelled: true, lastResort)) is not { } states)
        {
            return null;
        }

        List<int> crossed = [];
        for (int i = 1; i < states.Count - 1; i++)
        {
            (State at, State next) = (states[i], states[i + 1]);
            if (lastResort && Crossings(at.Square, at.Side, at.Slot, Opposite(next.Side), next.Slot, pipe, lastResort) is { Forced: > 0 })
            {
                crossed.Add(at.Square);
            }
        }

        return Lay(states, pipe, from, to) is { } laidOut ? (laidOut.Squares, laidOut.Levels, crossed) : null;
    }

    public End? JointsOn((List<int> Squares, List<int> Levels) belt, int after = 0)
    {
        (List<int> squares, List<int> crossings) = belt;
        Dictionary<int, Joint> joints = [];
        int last = squares.Count - 1;
        for (int i = last - 1; i >= Math.Max(1, after + 1); i--)
        {
            int square = squares[i];
            if (stacked[square] != 1 || crossings[i - 1] != crossings[i])
            {
                continue;
            }

            (Side into, Side outOf) = (SideTowards(square, squares[i - 1]), SideTowards(square, squares[i + 1]));
            List<Side> sides = [.. Compass.Where(side => side != into && side != outOf && IsInside(square, side))];
            if (sides.Count > 0)
            {
                joints[square] = new Joint(crossings[i], sides);
            }
        }

        if (joints.Count == 0)
        {
            return null;
        }

        int x0 = joints.Keys.Min(square => square % width);
        int y0 = joints.Keys.Min(square => square / width);
        int x1 = joints.Keys.Max(square => square % width);
        int y1 = joints.Keys.Max(square => square / width);
        return new End(new GridRectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Outside: false, joints);
    }

    private Side SideTowards(int square, int neighbour) =>
        (neighbour - square) switch
        {
            var d when d == -width => Side.South,
            1 => Side.East,
            var d when d == width => Side.North,
            _ => Side.West,
        };

    private bool IsInside(int square, Side side)
    {
        (int x, int y) = (square % width, square / width);
        return side switch
        {
            Side.South => y > 0,
            Side.East => x < width - 1,
            Side.North => y < depth - 1,
            _ => x > 0,
        };
    }

    private List<State>? Search(End from, End to, bool pipe, bool levelled, bool lastResort)
    {
        Dictionary<State, long> cost = [];
        Dictionary<State, State?> before = [];
        var open = new PriorityQueue<State, (long Estimate, long Left)>();
        foreach (int square in Ends(from))
        {
            long beyond = from.Outside ? Step * DistanceTo(square, from.Space) : 0;
            long left = Step * DistanceTo(square, to.Space);
            for (int level = 0; level < (levelled ? levels : 1); level++)
            {
                if (levelled && JointAt(from, square) is { } joint && level != joint.Level)
                {
                    continue;
                }

                var start = new State(square, Side.Lift, 0, level);
                cost[start] = beyond + (High * level);
                before[start] = null;
                open.Enqueue(start, (cost[start] + left, left));
            }
        }

        while (open.TryDequeue(out State state, out (long Estimate, long Left) priority))
        {
            long here = cost[state];
            if (here + priority.Left != priority.Estimate)
            {
                continue;
            }

            if (state.Ends)
            {
                List<State> states = [];
                for (State? at = state; at is { } s; at = before[s])
                {
                    states.Add(s);
                }

                states.Reverse();
                return states;
            }

            (int x, int y) = (state.Square % width, state.Square / width);
            foreach (Side side in Compass)
            {
                if (side == state.Side || (state.Side == Side.Lift && JointAt(from, state.Square) is { } leaving && !leaving.Sides.Contains(side)))
                {
                    continue;
                }

                (int nx, int ny) = (x + Offsets[(int)side].X, y + Offsets[(int)side].Y);
                if (nx < 0 || ny < 0 || nx >= width || ny >= depth)
                {
                    continue;
                }

                int next = (ny * width) + nx;
                Joint? joining = JointAt(to, next);
                bool arrives = IsEnd(next, to) && (joining is null || joining.Sides.Contains(Opposite(side)));

                bool passes = joining is null && JointAt(from, next) is null;
                bool turns = state.Side != Side.Lift && side != Opposite(state.Side);

                long beyond = to.Outside ? Step * DistanceTo(next, to.Space) : 0;

                int slots = (Across(state.Square, side)?.Count ?? 0) + 1;
                for (int slot = 0; slot < slots; slot++)
                {
                    if ((state.Side == Side.Lift ? (0, 0) : Crossings(state.Square, state.Side, state.Slot, side, slot, pipe, lastResort)) is not (int crossed, int forced))
                    {
                        continue;
                    }

                    (int lowest, int highest) = !levelled ? (0, 0) : turns ? (0, levels - 1) : (state.Level, state.Level);
                    for (int level = lowest; level <= highest; level++)
                    {
                        if (levelled && !Climbs(state.Square, state.Level, level))
                        {
                            continue;
                        }

                        long step = Step + (turns ? Turn : 0) + (Cross * crossed) + (LastResortCross * forced) + Climb(level - state.Level);
                        if (arrives && (!levelled || joining is null || level == joining.Level))
                        {
                            Reach(new State(next, Opposite(side), slot, level, Ends: true), state, here + step + beyond, 0);
                        }

                        if (passes && (levelled ? !taken[(next * levels) + level] : HasFreeLevel(next)))
                        {
                            Reach(new State(next, Opposite(side), slot, level), state, here + step, Step * DistanceTo(next, to.Space));
                        }
                    }
                }
            }
        }

        return null;

        void Reach(State reached, State from, long total, long left)
        {
            if (cost.TryGetValue(reached, out long known) && known <= total)
            {
                return;
            }

            cost[reached] = total;
            before[reached] = from;
            open.Enqueue(reached, (total + left, left));
        }
    }

    private static Side Opposite(Side side) => (Side)(((int)side + 2) % 4);

    private List<State>? Levelled(List<State> way, End from, End to)
    {
        const long None = long.MaxValue;
        int last = way.Count - 1;
        List<int> corners = [0];
        for (int i = 1; i < last; i++)
        {
            if (way[i].Square - way[i - 1].Square != way[i + 1].Square - way[i].Square)
            {
                corners.Add(i);
            }
        }

        corners.Add(last);
        int runs = corners.Count - 1;
        long[,] best = new long[runs, levels];
        int[,] came = new int[runs, levels];
        for (int run = 0; run < runs; run++)
        {
            for (int level = 0; level < levels; level++)
            {
                best[run, level] = None;
                if (!Open(run, level)
                    || (run == 0 && JointAt(from, way[0].Square) is { } leaving && level != leaving.Level)
                    || (run == runs - 1 && JointAt(to, way[last].Square) is { } joining && level != joining.Level))
                {
                    continue;
                }

                if (run == 0)
                {
                    best[run, level] = High * level;
                    continue;
                }

                for (int before = 0; before < levels; before++)
                {
                    if (best[run - 1, before] != None && Climbs(way[corners[run]].Square, before, level)
                        && best[run - 1, before] + Climb(level - before) < best[run, level])
                    {
                        best[run, level] = best[run - 1, before] + Climb(level - before);
                        came[run, level] = before;
                    }
                }
            }
        }

        int top = Enumerable.Range(0, levels).MinBy(level => best[runs - 1, level]);
        if (best[runs - 1, top] == None)
        {
            return null;
        }

        int[] picked = new int[runs];
        for (int run = runs - 1; run >= 0; run--)
        {
            picked[run] = top;
            top = came[run, top];
        }

        int RunOf(int crossing) => corners.FindLastIndex(corner => corner <= crossing) is var run && run < runs ? run : runs - 1;
        return [.. way.Select((state, i) => state with { Level = picked[RunOf(Math.Max(0, i - 1))] })];

        bool Open(int run, int level)
        {
            for (int i = corners[run]; i <= corners[run + 1]; i++)
            {
                if (i != 0 && i != last && taken[(way[i].Square * levels) + level])
                {
                    return false;
                }
            }

            return true;
        }
    }

    private bool HasFreeLevel(int square)
    {
        for (int level = 0; level < levels; level++)
        {
            if (!taken[(square * levels) + level])
            {
                return true;
            }
        }

        return false;
    }

    private static long Climb(int levels) => (levels == 0 ? 0 : BeltFloor.ClimbNeedsLift(levels) ? LiftUp : Ramp) + (High * Math.Abs(levels));

    private bool Climbs(int square, int from, int to)
    {
        for (int level = Math.Min(from, to); level <= Math.Max(from, to); level++)
        {
            if (level != from && taken[(square * levels) + level])
            {
                return false;
            }
        }

        return true;
    }

    private (List<int> Squares, List<int> Levels)? Lay(List<State> states, bool pipe, End from, End to)
    {
        List<int> squares = [.. states.Select(state => state.Square)];
        if (squares.Distinct().Count() != squares.Count)
        {
            return null;
        }

        int belt = laid++;
        pipes.Add(pipe);
        List<int> crossings = [];
        for (int i = 1; i < states.Count; i++)
        {
            Side side = Opposite(states[i].Side);
            List<int> across = Across(states[i - 1].Square, side, create: true)!;
            across.Insert(states[i].Slot, belt);
            crossings.Add(states[i].Level);
        }

        for (int i = 0; i < states.Count; i++)
        {
            int square = states[i].Square;
            (int low, int high) = i == 0 ? Through(from, states[i].Level)
                : i == states.Count - 1 ? Through(to, states[i].Level)
                : (Math.Min(states[i].Level, states[i + 1].Level), Math.Max(states[i].Level, states[i + 1].Level));
            for (int level = low; level <= high; level++)
            {
                taken[(square * levels) + level] = true;
            }

            stacked[square]++;
        }

        return (squares, crossings);

        (int Low, int High) Through(End end, int level) => end.Lift switch
        {
            LiftSpan.Up => (level, levels - 1),
            LiftSpan.Down => (0, level),
            _ => (0, levels - 1),
        };
    }

    private (int Crossed, int Forced)? Crossings(int square, Side inSide, int inSlot, Side outSide, int outSlot, bool pipe, bool lastResort)
    {
        const int New = -1;
        List<(int Belt, Side Side)> round = [];
        foreach (Side side in Compass)
        {
            List<int> belts = [.. Across(square, side) ?? []];
            if (side == inSide)
            {
                belts.Insert(inSlot, New);
            }

            if (side == outSide)
            {
                belts.Insert(outSlot, New);
            }

            if (side is Side.North or Side.West)
            {
                belts.Reverse();
            }

            round.AddRange(belts.Select(belt => (belt, side)));
        }

        int first = round.FindIndex(entry => entry.Belt == New);
        int second = round.FindLastIndex(entry => entry.Belt == New);
        bool straight = outSide == Opposite(inSide);
        (int crossed, int forced) = (0, 0);
        foreach (IGrouping<int, (int Index, Side Side)> belt in round
            .Select((entry, index) => (entry.Belt, Index: index, entry.Side))
            .Where(entry => entry.Belt != New)
            .GroupBy(entry => entry.Belt, entry => (entry.Index, entry.Side)))
        {
            (int Index, Side Side)[] ends = [.. belt];
            if (ends.Length != 2)
            {
                continue;
            }

            bool inside = first < ends[0].Index && ends[0].Index < second;
            if (inside == (first < ends[1].Index && ends[1].Index < second))
            {
                if (pipes[belt.Key] != pipe)
                {
                    return null;
                }

                continue;
            }

            bool through = ends[1].Side == Opposite(ends[0].Side);
            if (straight && through && (int)ends[0].Side % 2 != (int)inSide % 2)
            {
                crossed++;
            }
            else if (lastResort && pipes[belt.Key] == pipe && !(straight && through))
            {
                forced++;
            }
            else
            {
                return null;
            }
        }

        return (crossed, forced);
    }

    private List<int>? Across(int square, Side side, bool create = false)
    {
        (int x, int y) = (square % width, square / width);
        (List<int>?[] sides, int index, bool inside) = side switch
        {
            Side.South => (northSides, square - width, y > 0),
            Side.East => (eastSides, square, x < width - 1),
            Side.North => (northSides, square, y < depth - 1),
            _ => (eastSides, square - 1, x > 0),
        };
        if (!inside)
        {
            return null;
        }

        if (create)
        {
            sides[index] ??= [];
        }

        return sides[index];
    }

    private bool Free(int square) => stacked[square] == 0;

    private bool IsEnd(int square, End end) =>
        end.Joints is { } joints ? joints.ContainsKey(square) : Free(square) && (end.Outside ? OnEdge(square) : Within(square, end.Space));

    private static Joint? JointAt(End end, int square) => end.Joints?.GetValueOrDefault(square);

    private IEnumerable<int> Ends(End end) => SquaresIn(new GridRectangle(0, 0, width, depth)).Where(square => IsEnd(square, end));

    private bool OnEdge(int square)
    {
        (int x, int y) = (square % width, square / width);
        return x == 0 || y == 0 || x == width - 1 || y == depth - 1;
    }

    private bool Within(int square, GridRectangle rectangle)
    {
        (int x, int y) = (square % width, square / width);
        return x >= rectangle.X && y >= rectangle.Y && x < rectangle.X + rectangle.Width && y < rectangle.Y + rectangle.Depth;
    }

    private int DistanceTo(int square, GridRectangle rectangle)
    {
        (int x, int y) = (square % width, square / width);
        int dx = Math.Max(0, Math.Max(rectangle.X - x, x - (rectangle.X + rectangle.Width - 1)));
        int dy = Math.Max(0, Math.Max(rectangle.Y - y, y - (rectangle.Y + rectangle.Depth - 1)));
        return dx + dy;
    }

    private IEnumerable<int> SquaresIn(GridRectangle rectangle)
    {
        for (int y = Math.Max(0, rectangle.Y); y < Math.Min(depth, rectangle.Y + rectangle.Depth); y++)
        {
            for (int x = Math.Max(0, rectangle.X); x < Math.Min(width, rectangle.X + rectangle.Width); x++)
            {
                yield return (y * width) + x;
            }
        }
    }
}

file readonly record struct State(int Square, Side Side, int Slot, int Level, bool Ends = false);

file sealed record End(GridRectangle Space, bool Outside, IReadOnlyDictionary<int, Joint>? Joints = null, bool Leaves = false, LiftSpan Lift = LiftSpan.Whole);

file enum LiftSpan
{
    Whole,

    Up,

    Down,
}

file sealed record Joint(int Level, IReadOnlyList<Side> Sides);

file enum Side
{
    South,
    East,
    North,
    West,
    Lift,
}
