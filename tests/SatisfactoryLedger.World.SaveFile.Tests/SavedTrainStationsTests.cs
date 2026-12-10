using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedTrainStationsTests
{
    private static readonly BuildableId Station = Id("Build_TrainStation_C_2147385646");

    private static TrainStation Skovde => Assert.Single(Save.Rails.Stations);

    [Fact]
    public void The_test_world_has_one_train_station_with_its_name_and_track()
    {
        Assert.Equal(
            (Station, "Skövde", Id("Build_RailroadTrackIntegrated_C_2147385645")),
            (Skovde.Id, Skovde.Name, Skovde.Track));
    }

    [Fact]
    public void A_train_station_keeps_the_identifier_its_timetable_stops_point_at()
    {
        Assert.Equal(Id("FGTrainStationIdentifier_2147385642"), Skovde.Identifier);
    }

    [Fact]
    public void A_train_stations_platforms_are_in_their_row_from_the_station_out_with_their_kind_and_track()
    {
        Assert.Equal(
            [
                (FluidPlatform, PlatformKind.Fluid, Id("Build_RailroadTrackIntegrated_C_2147387473")),
                (FreightPlatformUnloading, PlatformKind.Freight, Id("Build_RailroadTrackIntegrated_C_2147427751")),
                (FreightPlatformLoading, PlatformKind.Freight, Id("Build_RailroadTrackIntegrated_C_2147409099")),
            ],
            Skovde.Platforms.Select(platform => (platform.Id, platform.Kind, platform.Track)));
    }

    [Fact]
    public void A_platform_built_turned_round_faces_the_other_way_to_its_station()
    {
        Assert.Equal(
            [new PointInMetres(-1, 0, 0), new PointInMetres(1, 0, 0), new PointInMetres(-1, 0, 0), new PointInMetres(-1, 0, 0)],
            [Skovde.Facing, .. Skovde.Platforms.Select(platform => platform.Facing)]);
    }

    [Fact]
    public void The_pipe_test_world_has_three_named_train_stations_each_with_a_fluid_platform()
    {
        Assert.Equal(
            [("Skövde", PlatformKind.Fluid), ("Tilburg", PlatformKind.Fluid), ("Timmersdala", PlatformKind.Fluid)],
            PipeTestWorldSave.Rails.Stations.Select(station => (station.Name, Assert.Single(station.Platforms).Kind)).OrderBy(station => station.Name, StringComparer.Ordinal));
    }

    [Fact]
    public void Freight_and_fluid_platforms_stay_stations_in_the_world_graph()
    {
        Assert.All(
            Skovde.Platforms,
            platform => Assert.Single(Save.Buildables, buildable => buildable.Id == platform.Id));
    }

    [Fact]
    public void The_test_worlds_hold_no_buffer_stops()
    {
        Assert.Equal((0, 0), (Save.Rails.BufferStops.Count, PipeTestWorldSave.Rails.BufferStops.Count));
    }
}
