using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class TrainRiskKindsTests
{
    public static TheoryData<TrainRiskKind> EveryKind => [.. Enum.GetValues<TrainRiskKind>()];

    [Theory]
    [MemberData(nameof(EveryKind))]
    public void Every_kind_has_a_title_a_summary_and_its_source_on_the_Satisfactory_Wiki(TrainRiskKind kind)
    {
        RiskKindRow<TrainRiskOrder> row = TrainRiskKinds.Of(kind);

        Assert.All([row.Title, row.Summary, row.Source], text => Assert.False(string.IsNullOrWhiteSpace(text)));
        Assert.Equal(("https", "satisfactory.wiki.gg"), (row.SourceUrl.Scheme, row.SourceUrl.Host));
    }

    [Theory]
    [MemberData(nameof(EveryKind))]
    public void Every_kinds_summary_is_one_sentence(TrainRiskKind kind)
    {
        string summary = TrainRiskKinds.Of(kind).Summary;

        Assert.EndsWith(".", summary, StringComparison.Ordinal);
        Assert.DoesNotContain(". ", summary, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TrainRiskKind.NoPath, "\"No path\"")]
    [InlineData(TrainRiskKind.StationUnreachableWithSignals, "\"Station unreachable with signals\"")]
    [InlineData(TrainRiskKind.InvalidLocomotivePlacement, "\"Invalid locomotive placement\"")]
    public void The_games_train_errors_quote_its_wording_and_come_first(TrainRiskKind kind, string wording)
    {
        RiskKindRow<TrainRiskOrder> row = TrainRiskKinds.Of(kind);

        Assert.StartsWith(wording, row.Summary, StringComparison.Ordinal);
        Assert.Equal(TrainRiskOrder.TrainErrors, row.Order);
    }
}
