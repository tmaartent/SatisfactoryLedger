using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.World.Tests;

public class VehiclesFixtureTests
{
    public const string TruckTestWorldVehiclesFixture = "Fixtures/TruckTestWorldVehicles.json";

    [Fact]
    public void The_Truck_Test_Worlds_stored_vehicles_are_what_the_job_works_out()
    {
        string computed = VehiclePathsResult.Compute(VehiclePathsDocument.From(TruckTestWorld.Document)).ToJson();
        if (Environment.GetEnvironmentVariable("REGENERATE_VEHICLE_FIXTURES") == "1")
        {
            File.WriteAllText(
                Path.Combine(Source(), TruckTestWorldVehiclesFixture),
                JsonNode.Parse(computed)!.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
            return;
        }

        Assert.True(
            File.Exists(TruckTestWorldVehiclesFixture) && VehiclePathsResult.FromJson(File.ReadAllText(TruckTestWorldVehiclesFixture)).ToJson() == computed,
            $"{TruckTestWorldVehiclesFixture} is not what the job works out now: a change to stored vehicles raises VehiclePathsResult.CurrentVersion; "
                + "then run this test with REGENERATE_VEHICLE_FIXTURES=1, and look at the diff");
    }

    [Fact]
    public void The_stored_vehicles_fixture_is_of_the_current_version()
    {
        Assert.Equal(VehiclePathsResult.CurrentVersion, VehiclePathsResult.FromJson(File.ReadAllText(TruckTestWorldVehiclesFixture)).Version);
    }

    private static string Source([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}
