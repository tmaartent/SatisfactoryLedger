using System.Diagnostics.CodeAnalysis;

namespace SatisfactoryLedger.World.Domain;

public sealed class IncomingItem
{
    private const double ShortfallShareOfNeed = 1e-4;

    private readonly Func<double> _couldBringMore;

    internal IncomingItem(ItemId item, double arriving, double need, IReadOnlyList<IncomingSource> sources, Func<double> couldBringMore)
    {
        Item = item;
        Arriving = arriving;
        Need = need;
        Sources = sources;
        _couldBringMore = couldBringMore;
    }

    public ItemId Item { get; }

    public double Arriving { get; }

    public double Need { get; }

    public IReadOnlyList<IncomingSource> Sources { get; }

    [SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Short is the glossary term, not the integer type.")]
    public double Short()
    {
        double shortfall = Need - (Arriving + _couldBringMore());
        return shortfall > Need * ShortfallShareOfNeed ? shortfall : 0;
    }
}
