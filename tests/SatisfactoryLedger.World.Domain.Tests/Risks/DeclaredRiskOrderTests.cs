using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Risks;

public class DeclaredRiskOrderTests
{
    private enum Kind
    {
        Later,
        First,
        NeedsMore,
    }

    [Fact]
    public void A_family_without_a_rank_lists_its_kinds_as_declared_and_its_risks_as_found()
    {
        Risk[] found = [new Risk(Kind.First, "a"), new Risk(Kind.Later, "b"), new Risk(Kind.First, "c")];

        RiskReport<Kind, Risk> report = DeclaredRiskOrder.Checked(
            found,
            new Dictionary<Kind, string> { [Kind.NeedsMore] = "The snapshot doesn't hold it." });

        Assert.Null(report.NotCheckedBecause);
        Assert.Equal(
            [
                new RiskKindCount<Kind>(Kind.Later, 1),
                new RiskKindCount<Kind>(Kind.First, 2),
                new RiskKindCount<Kind>(Kind.NeedsMore, 0, "The snapshot doesn't hold it."),
            ],
            report.Kinds);
        Assert.Equal(found, report.Risks);
    }

    private sealed record Risk(Kind Kind, string Piece) : IRisk<Kind>;
}
