using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class UnusedRailNetworkTests
{
    [Fact]
    public void A_risk_on_a_network_no_timetable_stops_on_is_marked_unused()
    {
        RailLayout layout = new RailLayoutBuilder().Track("lonely").BufferStop("west stop", "lonely", 0).Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.True(risk.Unused);
    }

    [Fact]
    public void A_risk_on_a_network_a_timetable_stops_on_is_not_marked()
    {
        RailLayout layout = new RailLayoutBuilder().Track("busy").BufferStop("west stop", "busy", 0)
            .Station("Depot", "busy").Train("train 1", "L", "Depot").Build();

        RailDesignRisk risk = Assert.Single(RailDesignRisks.Find(layout).Risks);

        Assert.False(risk.Unused);
    }

    [Fact]
    public void Only_the_network_no_train_stops_on_is_unused()
    {
        RailLayout layout = new RailLayoutBuilder().Track("busy").Track("lonely").BufferStop("busy stop", "busy", 0).BufferStop("lonely stop", "lonely", 0)
            .Station("Depot", "busy").Train("train 1", "L", "Depot").Build();

        Dictionary<string, bool> unused = RailDesignRisks.Find(layout).Risks.ToDictionary(risk => risk.SitsAt.Id, risk => risk.Unused);

        Assert.Equal(new Dictionary<string, bool> { ["busy"] = false, ["lonely"] = true }, unused);
    }
}
