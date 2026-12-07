using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Simulation;

internal sealed class SortRules
{
    private readonly FlowNetwork _network;
    private readonly FlowSplitter _splitter;
    private readonly HashSet<ItemId> _named;

    public SortRules(FlowNetwork network, FlowSplitter splitter)
    {
        _network = network;
        _splitter = splitter;
        _named = [.. (splitter.Rules ?? []).Where(rule => rule.Kind == SortRuleKind.Item).Select(rule => rule.Item!)];
    }

    public bool Takes(int edge, ItemId item) => RulesAt(edge).Any(rule => rule.Kind switch
    {
        SortRuleKind.Any => true,
        SortRuleKind.Item => rule.Item == item,
        SortRuleKind.AnyUndefined => !_named.Contains(item),
        _ => false,
    });

    public bool Overflows(int edge, ItemId item) => !Takes(edge, item) && RulesAt(edge).Any(rule => rule.Kind == SortRuleKind.Overflow);

    private IEnumerable<SortRule> RulesAt(int edge) =>
        _network.Ports[edge].From is { } port ? (_splitter.Rules ?? []).Where(rule => rule.Output == port) : [];
}
