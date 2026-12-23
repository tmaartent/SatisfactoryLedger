using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Results;

namespace SatisfactoryLedger.World.Tests;

public class RiskReportsTests
{
    private enum Kind
    {
        Stops,
        NeedsMore,
    }

    private enum Order
    {
        First,
    }

    [Fact]
    public void A_kind_that_is_not_checked_is_stored_with_its_reason_and_the_others_without_one()
    {
        var report = new RiskReport<Kind, Risk>(
            NotCheckedBecause: null,
            [new RiskKindCount<Kind>(Kind.Stops, 1), new RiskKindCount<Kind>(Kind.NeedsMore, 0, "The snapshot doesn't hold it.")],
            [new Risk(Kind.Stops)]);

        string json = JsonSerializer.Serialize(
            RiskReports.DocumentOf<Kind, Order, Risk, Kind, Order, string>(report, RowOf, risk => risk.Kind.ToString()),
            SimulationJson.Options);

        using JsonDocument stored = JsonDocument.Parse(json);
        JsonElement kinds = stored.RootElement.GetProperty("kinds");
        Assert.False(kinds[0].TryGetProperty("notCheckedBecause", out _));
        Assert.Equal("The snapshot doesn't hold it.", kinds[1].GetProperty("notCheckedBecause").GetString());
    }

    [Fact]
    public void A_kind_stored_before_kinds_had_a_reason_still_reads()
    {
        const string Stored =
            """{"kind":"stops","title":"Stops","summary":"It stops.","source":"Wiki","sourceUrl":"https://satisfactory.wiki.gg/","order":"first","count":2}""";

        RiskKindDocument<Kind, Order>? kind = JsonSerializer.Deserialize<RiskKindDocument<Kind, Order>>(Stored, SimulationJson.Options);

        Assert.Equal(
            new RiskKindDocument<Kind, Order>(Kind.Stops, "Stops", "It stops.", "Wiki", "https://satisfactory.wiki.gg/", Order.First, 2, NotCheckedBecause: null),
            kind);
    }

    private static RiskKindRow<Order> RowOf(Kind kind) =>
        new(kind.ToString(), "summary", "source", Order.First, new Uri("https://satisfactory.wiki.gg/"));

    private sealed record Risk(Kind Kind) : IRisk<Kind>;
}
