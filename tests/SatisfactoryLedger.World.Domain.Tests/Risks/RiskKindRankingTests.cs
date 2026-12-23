using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Risks;

public class RiskKindRankingTests
{
    private static readonly RiskKindRanking<Kind, Order> Ranking = new(kind => new RiskKindRow<Order>(
        kind.ToString(),
        "summary",
        "source",
        kind is Kind.Harmless ? Order.Later : Order.First,
        new Uri("https://satisfactory.wiki.gg/wiki/Vehicles")));

    private enum Kind
    {
        Harmless,
        Stops,
        NeedsMore,
    }

    private enum Order
    {
        First,
        Later,
    }

    [Fact]
    public void One_kind_is_not_checked_with_its_reason_while_the_others_show_their_counts()
    {
        RiskReport<Kind, Risk> report = Ranking.Checked(
            [new Risk(Kind.Harmless), new Risk(Kind.Stops), new Risk(Kind.Harmless)],
            notChecked: new Dictionary<Kind, string> { [Kind.NeedsMore] = "The snapshot doesn't hold it." });

        Assert.Null(report.NotCheckedBecause);
        Assert.Equal(
            [
                new RiskKindCount<Kind>(Kind.Stops, 1),
                new RiskKindCount<Kind>(Kind.NeedsMore, 0, "The snapshot doesn't hold it."),
                new RiskKindCount<Kind>(Kind.Harmless, 2),
            ],
            report.Kinds);
    }

    private sealed record Risk(Kind Kind) : IRisk<Kind>;
}
