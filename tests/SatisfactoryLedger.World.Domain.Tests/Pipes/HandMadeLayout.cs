using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

internal sealed class HandMadeLayout
{
    private const KnownPipeFacts EveryFact = KnownPipeFacts.PumpDirection | KnownPipeFacts.PumpPowerAndValveDirection | KnownPipeFacts.Gases;

    private readonly List<PipePart> parts = [];

    private readonly List<(BuildableId A, BuildableId B)> links = [];

    private readonly List<PipeEnd> ends = [];

    private readonly List<PipePiece> heights = [];

    private readonly List<FluidOutput> outputs = [];

    private readonly Dictionary<(BuildableId Pipe, BuildableId Next), double> endHeights = [];

    private KnownPipeFacts known = EveryFact;

    public HandMadeLayout Pipe(string id, double bottom, double? top = null, bool gas = false, bool mk2 = false)
    {
        parts.Add(new PipePart(BuildableId.Of(id), PipePartKind.Pipe, IsSegment: true, BottomMetres: bottom, CarriesGas: gas, IsMk2: mk2, TopMetres: top ?? bottom));
        heights.Add(new PipePiece(BuildableId.Of(id), top ?? bottom, CarriesGas: gas));
        return this;
    }

    public HandMadeLayout Junction(string id, double? at = null, bool gas = false)
    {
        parts.Add(new PipePart(BuildableId.Of(id), PipePartKind.Junction, CarriesGas: gas, TopMetres: at));
        return this;
    }

    public HandMadeLayout Pump(string id, double at, string? outlet = null, bool powered = true, double headLift = 20, bool gas = false)
    {
        BuildableId? pushesInto = outlet is null ? null : BuildableId.Of(outlet);
        parts.Add(new PipePart(BuildableId.Of(id), PipePartKind.Pump, HasPower: powered, Outlet: pushesInto, CarriesGas: gas, TopMetres: at));
        heights.Add(new PipePiece(BuildableId.Of(id), at, pushesInto is null ? null : new PumpLift(headLift, pushesInto), gas));
        return this;
    }

    public HandMadeLayout Buffer(string id, double at, double top, bool gas = false)
    {
        parts.Add(new PipePart(BuildableId.Of(id), PipePartKind.Buffer, CarriesGas: gas, BufferTopMetres: top, TopMetres: at));
        heights.Add(new PipePiece(BuildableId.Of(id), at, CarriesGas: gas));
        return this;
    }

    public HandMadeLayout Line(params string[] pieces)
    {
        links.AddRange(pieces.Zip(pieces.Skip(1), (a, b) => (BuildableId.Of(a), BuildableId.Of(b))));
        return this;
    }

    public HandMadeLayout Input(string machine, string pipe, double at, decimal? perMinute = null, string? fluid = null)
    {
        ends.Add(new PipeEnd(BuildableId.Of(machine), BuildableId.Of(pipe), IsStation: false, PutsIn: false, RateOf(perMinute), at, FluidOf(fluid)));
        return this;
    }

    public HandMadeLayout Output(string machine, string pipe, double at, decimal? perMinute = null, string? fluid = null, bool secondary = false)
    {
        ends.Add(new PipeEnd(BuildableId.Of(machine), BuildableId.Of(pipe), IsStation: false, PutsIn: true, RateOf(perMinute), at, FluidOf(fluid), secondary));
        outputs.Add(new FluidOutput(BuildableId.Of(pipe), at));
        return this;
    }

    public HandMadeLayout EndHeight(string pipe, string next, double metres)
    {
        endHeights[(BuildableId.Of(pipe), BuildableId.Of(next))] = metres;
        return this;
    }

    public HandMadeLayout TapOverAHeap(string name, string from, double heap) => this
        .Pipe($"{name} up", bottom: 10, top: 10 + heap - 0.1).Pipe($"{name} heap", bottom: 10 + heap - 0.1, top: 10 + heap).Pipe($"{name} down", bottom: 10, top: 10 + heap - 0.1)
        .Line(from, $"{name} up", $"{name} heap", $"{name} down")
        .Input($"{name} refinery", $"{name} down", at: 10);

    public HandMadeLayout Without(KnownPipeFacts missing)
    {
        known &= ~missing;
        return this;
    }

    public PipeLayout Build() => new(parts, links, Networks(), ends, known, heights, outputs, endHeights);

    public DesignRiskReport Risks() => DesignRisks.Find(Build());

    private static Rate? RateOf(decimal? perMinute) => perMinute is { } amount ? Rate.PerMinute(amount) : null;

    private static ItemId? FluidOf(string? fluid) => fluid is null ? null : ItemId.Of(fluid);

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
