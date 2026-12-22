using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

public class VehicleErrorTests
{
    [Theory]
    [InlineData("StationUnreachable", "Unable to reach station")]
    [InlineData("TooFewStations", "Too few stations")]
    [InlineData("NoFuel", "Out of fuel")]
    [InlineData("Deadlocked", "Vehicle has spent too long waiting for a junction")]
    public void A_saved_vehicle_error_reads_in_the_games_wording(string saved, string wording)
    {
        Vehicle vehicle = new(BuildableId.Of("truck"), VehicleType.Truck, "hauler", []) { Error = saved };

        Assert.Equal(wording, vehicle.ErrorWording);
    }

    [Fact]
    public void A_saved_vehicle_error_whose_wording_isnt_known_reads_as_its_words()
    {
        Vehicle vehicle = new(BuildableId.Of("truck"), VehicleType.Truck, "hauler", []) { Error = "NotOnPath" };

        Assert.Equal("Not on path", vehicle.ErrorWording);
    }

    [Fact]
    public void A_vehicle_without_a_saved_error_has_no_wording()
    {
        Assert.Null(new Vehicle(BuildableId.Of("truck"), VehicleType.Truck, "hauler", []).ErrorWording);
    }
}
