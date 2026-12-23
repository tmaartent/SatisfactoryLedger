using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Tests;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.World.Simulation.Tests;

[Trait("Rule", "BR-A30")]
public class FuelStopsTests
{
    private const string PackagedIonizedFuel = "Desc_PackagedIonizedFuel_C";

    private static readonly AnalysisDocument Analysis = AnalysisDocument.Compute(TruckTestWorld.Document.ToFlowNetwork());

    private static readonly VehiclePathsResult Result =
        VehiclePathsResult.Compute(VehiclePathsDocument.From(TruckTestWorld.Document)).WithTheFlow(Analysis, error: null);

    [Theory]
    [InlineData("IO IN", 0.0620, 600)]
    [InlineData("IO OUT", 0.0620, 600)]
    [InlineData("E1 IN", 0.1259, 600)]
    [InlineData("r1 IN", 0.1695, 599.27)]
    [InlineData("r2 in", 0.1421, 599.27)]
    public void A_fuel_stop_of_a_working_route_can_keep_up(string name, double needed, double couldBring)
    {
        string station = Assert.Single(TruckTestWorld.Layout.Stations, station => station.Name == name).Id.Id;
        FuelNeedResult need = Assert.Single(Result.FuelNeeds, need => need.Stop.Station == station);

        Assert.Equal(PackagedIonizedFuel, need.Fuel);
        Assert.Equal(needed, Rate.FromExactString(need.PerMinute).ToDouble(), 4);
        Assert.Equal(couldBring, Analysis.CouldBring[station].PerMinute[PackagedIonizedFuel], 2);
        Assert.Null(Analysis.CouldBring[station].Unreliable);
        Assert.DoesNotContain(Result.VehicleRisks.Risks, risk => risk.Kind == VehicleRiskKind.FuelStopCantKeepUp);
    }

    [Fact]
    public void No_fuel_stop_of_the_Truck_Test_World_is_short_and_the_stations_whose_need_isnt_known_are_named()
    {
        RiskKindDocument<VehicleRiskKind, VehicleRiskOrder> kind = Assert.Single(Result.VehicleRisks.Kinds, kind => kind.Kind == VehicleRiskKind.FuelStopCantKeepUp);

        Assert.Equal(0, kind.Count);
        Assert.Equal("Not checked at B1 WRONG IN LOOP 1, B1 WRONG IN LOOP 2, B1 WRONG OUT LOOP 1, B1 WRONG OUT LOOP 2, b2 in, a truck station without a name: "
            + "a vehicle that stops there hasn't docked twice at any of its stops yet, so its round trip isn't known.\n"
            + "Not checked at E2 Wrong In: a vehicle that stops there has a leg that can't be predicted.", kind.NotCheckedBecause);
    }
}
