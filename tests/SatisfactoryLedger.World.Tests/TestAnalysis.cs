using SatisfactoryLedger.World.Contracts.Analysis;

namespace SatisfactoryLedger.World.Tests;

internal sealed class TestAnalysis
{
    private readonly List<MachineStateDocument> _machines = [];
    private readonly List<UnusedSupplyDocument> _unused = [];
    private readonly Dictionary<string, Dictionary<string, double>> _into = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CouldBringDocument> _couldBring = new(StringComparer.Ordinal);

    public TestAnalysis Running(string id) => Machine(new MachineStateDocument(id, 1, MachineLimit.None));

    public TestAnalysis Starved(string id, string item, double share) => Machine(new MachineStateDocument(
        id, share, MachineLimit.Starved, item, new Dictionary<string, double> { [item] = share }, new Dictionary<string, double>()));

    public TestAnalysis Blocked(string id, string item, double share) => Machine(new MachineStateDocument(
        id, share, MachineLimit.OutputBlocked, item, new Dictionary<string, double>(), new Dictionary<string, double> { [item] = share }));

    public TestAnalysis Into(string id, string item, double perMinute)
    {
        (_into.TryGetValue(id, out Dictionary<string, double>? flows) ? flows : _into[id] = new(StringComparer.Ordinal))[item] = perMinute;
        return this;
    }

    public TestAnalysis CouldBring(string station, string fuel, double perMinute, CouldBringUnreliable? unreliable = null)
    {
        _couldBring[station] = new CouldBringDocument(new Dictionary<string, double> { [fuel] = perMinute }, unreliable);
        return this;
    }

    public TestAnalysis Unused(string id, string item, double offered, double delivered)
    {
        _unused.Add(new UnusedSupplyDocument(id, item, offered, delivered));
        return this;
    }

    public AnalysisDocument Build() => AnalysisDocument.FromJson(new AnalysisDocument(
        AnalysisDocument.CurrentVersion,
        _machines,
        [],
        _unused,
        [],
        [],
        _into.ToDictionary(entry => entry.Key, entry => (IReadOnlyDictionary<string, double>)entry.Value, StringComparer.Ordinal),
        _couldBring).ToJson());

    private TestAnalysis Machine(MachineStateDocument state)
    {
        _machines.Add(state);
        return this;
    }
}
