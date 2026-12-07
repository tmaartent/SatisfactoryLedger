namespace SatisfactoryLedger.World.Domain.Tracing;

public sealed record MoreCapacity(string Tier, int Lines, double Carries)
{
    public static MoreCapacity? For(Logistics conduit, double offeredMore, IEnumerable<TransportTier> tiers)
    {
        LogisticsKind kind = conduit.Kind == LogisticsKind.PipeNetwork ? LogisticsKind.Pipe : conduit.Kind;
        double carries = Math.Round((conduit.Capacity?.ToDouble() ?? 0) + offeredMore, 6);

        List<TransportTier> ofItsKind = [.. tiers.Where(tier => tier.Kind == kind).OrderBy(tier => tier.Capacity).ThenBy(tier => tier.Id, StringComparer.Ordinal)];
        if (ofItsKind.Count == 0)
        {
            return null;
        }

        TransportTier? enough = ofItsKind.Find(tier => tier.Capacity >= carries - TraceStarts.Tolerance);
        if (enough is not null)
        {
            return new MoreCapacity(enough.Id, 1, carries);
        }

        TransportTier highest = ofItsKind.First(tier => tier.Capacity == ofItsKind[^1].Capacity);
        return new MoreCapacity(highest.Id, (int)Math.Ceiling((carries - TraceStarts.Tolerance) / highest.Capacity), carries);
    }
}
