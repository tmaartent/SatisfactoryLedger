namespace SatisfactoryLedger.World.Domain.Arrangement;

public static class SupplyLines
{
    private const double Nothing = 1e-6;

    public static IReadOnlyList<SupplyLeg> Plan(ItemSupply supply, IReadOnlyDictionary<string, GridRectangle> ends)
    {
        ArgumentNullException.ThrowIfNull(supply);
        ArgumentNullException.ThrowIfNull(ends);
        List<Source> sources = [.. supply.Sources
            .Where(source => ends.ContainsKey(source.Id) && source.PerMinute > Nothing)
            .Select(source => new Source(source.Id, source.PerMinute, Feeder: null))];
        List<SupplyEnd> consumers = [.. supply.Consumers.Where(consumer => ends.ContainsKey(consumer.Id) && consumer.PerMinute > Nothing)];
        List<Leg> legs = [];

        void Draw(Source source, double perMinute)
        {
            source.PerMinute -= perMinute;
            if (source.PerMinute <= Nothing)
            {
                sources.Remove(source);
            }

            for (Leg? stretch = source.Feeder; stretch is not null; stretch = stretch.Before)
            {
                stretch.PerMinute += perMinute;
            }
        }

        void Tap(SupplyEnd consumer, double perMinute)
        {
            int index = consumers.IndexOf(consumer);
            if (consumer.PerMinute - perMinute > Nothing)
            {
                consumers[index] = consumer with { PerMinute = consumer.PerMinute - perMinute };
            }
            else
            {
                consumers.RemoveAt(index);
            }
        }

        while (sources.Count > 0 && consumers.Count > 0)
        {
            Source start = sources.OrderByDescending(source => source.PerMinute).ThenBy(source => source.Id, StringComparer.Ordinal).First();
            List<SupplyEnd> fed = [.. consumers.Where(start.MayFeed)];
            double needed = fed.Sum(consumer => consumer.PerMinute);
            if (needed <= Nothing)
            {
                sources.Remove(start);
                continue;
            }

            double flow = Math.Min(Math.Min(start.PerMinute, supply.Capacity), needed);
            Draw(start, flow);
            string at = start.Id;
            bool overflow = start.Feeder is not null;

            Leg? into = null;
            while (flow > Nothing && Nearest(consumers.Where(start.MayFeed), at, consumer => consumer.Id) is { } next)
            {
                var line = new Leg(at, next.Id, flow, Injection: false, overflow, Before: null) { Off = into ?? (overflow ? start.Feeder : null) };
                legs.Add(line);
                if (line.From != line.To)
                {
                    into = line;
                }

                overflow &= at == next.Id;
                needed -= next.PerMinute;
                while (!supply.Pipe && flow < next.PerMinute - Nothing && supply.Capacity - flow > Nothing
                    && Nearest(sources.Where(source => source.MayFeed(next)), next.Id, source => source.Id) is { } extra)
                {
                    double drawn = Math.Min(Math.Min(extra.PerMinute, supply.Capacity - flow), next.PerMinute + needed - flow);
                    var topUp = new Leg(extra.Id, next.Id, drawn, Injection: true, Overflow: extra.Feeder is not null, Before: extra.Feeder)
                    {
                        Onto = line,
                        Off = extra.Feeder,
                    };
                    legs.Add(topUp);
                    Draw(extra, drawn);

                    if (sources.Remove(extra))
                    {
                        sources.Add(new Source(next.Id, extra.PerMinute, topUp));
                    }

                    flow += drawn;
                }

                double tapped = Math.Min(flow, next.PerMinute);
                Tap(next, tapped);
                needed += next.PerMinute - tapped;
                flow -= tapped;
                at = next.Id;
            }
        }

        List<Leg> belts = [.. legs.Where(leg => leg.From != leg.To)];
        var numbers = new Dictionary<Leg, int>(ReferenceEqualityComparer.Instance);
        foreach ((Leg leg, int number) in belts.Select((leg, number) => (leg, number)))
        {
            numbers[leg] = number;
        }

        int? NumberOf(Leg? leg) => leg is not null && numbers.TryGetValue(leg, out int number) ? number : null;
        return [.. belts.Select(leg => new SupplyLeg(
            leg.From, leg.To, supply.Item, supply.Pipe, leg.PerMinute, leg.Injection, leg.Overflow, NumberOf(leg.Onto), NumberOf(leg.Off)))];

        T? Nearest<T>(IEnumerable<T> candidates, string to, Func<T, string> idOf)
            where T : class => candidates
            .OrderBy(candidate => HalfSquaresApart(ends[idOf(candidate)], ends[to]))
            .ThenBy(idOf, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private static long HalfSquaresApart(GridRectangle a, GridRectangle b) =>
        Math.Abs((2L * a.X) + a.Width - (2L * b.X) - b.Width) + Math.Abs((2L * a.Y) + a.Depth - (2L * b.Y) - b.Depth);

    private sealed class Source(string id, double perMinute, Leg? Feeder)
    {
        public string Id { get; } = id;

        public double PerMinute { get; set; } = perMinute;

        public Leg? Feeder { get; } = Feeder;

        public bool MayFeed(SupplyEnd consumer) => Feeder is not null || consumer.Id != Id;
    }

    private sealed record Leg(string From, string To, double PerMinute, bool Injection, bool Overflow, Leg? Before)
    {
        public double PerMinute { get; set; } = PerMinute;

        public Leg? Onto { get; init; }

        public Leg? Off { get; init; }
    }
}
