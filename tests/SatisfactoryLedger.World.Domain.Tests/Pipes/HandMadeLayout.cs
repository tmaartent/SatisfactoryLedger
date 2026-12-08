using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

internal sealed class HandMadeLayout
{
    private const KnownPipeFacts EveryFact = KnownPipeFacts.PumpDirection | KnownPipeFacts.PumpPowerAndValveDirection | KnownPipeFacts.Gases;

    private readonly List<PipePart> parts = [];

    private readonly List<(BuildableId A, BuildableId B)> links = [];

    private readonly List<PipeEnd> ends = [];

    public HandMadeLayout Pipe(string id, double bottom, bool gas = false)
    {
        parts.Add(new PipePart(BuildableId.Of(id), PipePartKind.Pipe, IsSegment: true, BottomMetres: bottom, CarriesGas: gas));
        return this;
    }

    public HandMadeLayout Junction(string id, bool gas = false)
    {
        parts.Add(new PipePart(BuildableId.Of(id), PipePartKind.Junction, CarriesGas: gas));
        return this;
    }

    public HandMadeLayout Line(params string[] pieces)
    {
        links.AddRange(pieces.Zip(pieces.Skip(1), (a, b) => (BuildableId.Of(a), BuildableId.Of(b))));
        return this;
    }

    public HandMadeLayout Input(string machine, string pipe, double at)
    {
        ends.Add(new PipeEnd(BuildableId.Of(machine), BuildableId.Of(pipe), IsStation: false, PutsIn: false, EndMetres: at));
        return this;
    }

    public HandMadeLayout Output(string machine, string pipe, double at)
    {
        ends.Add(new PipeEnd(BuildableId.Of(machine), BuildableId.Of(pipe), IsStation: false, PutsIn: true, EndMetres: at));
        return this;
    }

    public PipeLayout Build() => new(parts, links, Networks(), ends, EveryFact, [], [], new Dictionary<(BuildableId, BuildableId), double>());

    public DesignRiskReport Risks() => DesignRisks.Find(Build());

    private List<IReadOnlySet<BuildableId>> Networks()
    {
        ILookup<BuildableId, BuildableId> touching = links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        HashSet<BuildableId> placed = [];
        List<IReadOnlySet<BuildableId>> networks = [];
        foreach (PipePart part in parts.Where(part => !placed.Contains(part.Id)))
        {
            HashSet<BuildableId> network = [part.Id];
            Queue<BuildableId> next = new([part.Id]);
            while (next.TryDequeue(out BuildableId? piece))
            {
                foreach (BuildableId other in touching[piece].Where(network.Add))
                {
                    next.Enqueue(other);
                }
            }

            placed.UnionWith(network);
            networks.Add(network);
        }

        return networks;
    }
}
