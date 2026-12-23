using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A30")]
public sealed class FuelNeedsTests
{
    private const string Coal = "Desc_Coal_C";

    private const string CompactedCoal = "Desc_CompactedCoal_C";

    [Fact]
    public void A_vehicle_needs_the_fuel_of_its_round_trip_every_time_it_docks()
    {
        FuelNeed.Known need = KnownNeedAt("mine", RoundTripOf1200Metres()
            .Station("mine", "a").Station("smelter", "b", canRefuel: false)
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("mine", "truck", secondsBetweenDocks: 120));

        Assert.Equal(ItemId.Of(Coal), need.Fuel);
        Assert.Equal(Rate.PerMinute(10), need.PerMinute);
    }

    [Fact]
    public void A_vehicles_need_is_split_evenly_over_the_stops_that_can_refuel_it()
    {
        VehiclePathLayoutBuilder world = RoundTripOf1200Metres()
            .Station("mine", "a").Station("smelter", "b")
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("mine", "truck", secondsBetweenDocks: 120);

        Assert.Equal(Rate.PerMinute(5), KnownNeedAt("mine", world).PerMinute);
        Assert.Equal(Rate.PerMinute(5), KnownNeedAt("smelter", world).PerMinute);
    }

    [Fact]
    public void A_station_the_vehicle_stops_at_twice_a_round_trip_gets_two_shares()
    {
        VehiclePathLayoutBuilder world = RoundTripOf1200Metres()
            .Path("further", "a", "c", virtualMetres: 300)
            .Path("and back", "c", "a", virtualMetres: 300)
            .Station("mine", "a").Station("smelter", "b", canRefuel: false).Station("foundry", "c")
            .Vehicle("truck", "a", "b", "a", "c").Fuelled("truck", Coal)
            .Record("foundry", "truck", secondsBetweenDocks: 120);

        Assert.Equal(Rate.PerMinute(10), KnownNeedAt("mine", world).PerMinute);
        Assert.Equal(Rate.PerMinute(5), KnownNeedAt("foundry", world).PerMinute);
    }

    [Fact]
    public void A_station_needs_what_all_its_vehicles_need_with_the_share_of_each()
    {
        FuelNeed.Known need = KnownNeedAt("mine", RoundTripOf1200Metres()
            .Station("mine", "a").Station("smelter", "b", canRefuel: false)
            .Vehicle("fast", "a", "b").Fuelled("fast", Coal).Record("mine", "fast", secondsBetweenDocks: 60)
            .Vehicle("slow", "a", "b").Fuelled("slow", Coal).Record("mine", "slow", secondsBetweenDocks: 120));

        Assert.Equal(Rate.PerMinute(30), need.PerMinute);
        Assert.Equal(
            [new FuelShare(VehiclePathLayoutBuilder.Id("fast"), Rate.PerMinute(20)), new FuelShare(VehiclePathLayoutBuilder.Id("slow"), Rate.PerMinute(10))],
            need.Shares);
    }

    [Fact]
    public void The_time_between_docks_of_another_stop_is_the_same_round_trip()
    {
        FuelNeed.Known need = KnownNeedAt("mine", RoundTripOf1200Metres()
            .Station("mine", "a").Station("smelter", "b", canRefuel: false)
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("mine", "truck", secondsBetweenDocks: 0)
            .Record("smelter", "truck", secondsBetweenDocks: 120));

        Assert.Equal(Rate.PerMinute(10), need.PerMinute);
    }

    [Fact]
    public void A_vehicle_that_hasnt_docked_twice_at_any_stop_makes_the_need_unknown()
    {
        FuelNeed need = NeedAt("mine", RoundTripOf1200Metres()
            .Station("mine", "a")
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("mine", "truck", secondsBetweenDocks: 0));

        Assert.Equal(FuelNeedUnknown.NoTwoDocks, WhyUnknown(need));
    }

    [Fact]
    public void A_leg_that_cant_be_predicted_makes_the_need_unknown()
    {
        FuelNeed need = NeedAt("mine", RoundTripOf1200Metres()
            .Path("the same length back", "b", "a", virtualMetres: 500)
            .Station("mine", "a")
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("mine", "truck", secondsBetweenDocks: 120));

        Assert.Equal(FuelNeedUnknown.NoPredictedRoute, WhyUnknown(need));
    }

    [Theory]
    [InlineData("Desc_Fuel_C")]
    [InlineData(null)]
    public void A_fuel_whose_energy_isnt_held_makes_the_need_unknown(string? fuel)
    {
        VehiclePathLayoutBuilder world = RoundTripOf1200Metres()
            .Station("mine", "a")
            .Vehicle("truck", "a", "b")
            .Record("mine", "truck", secondsBetweenDocks: 120);

        Assert.Equal(FuelNeedUnknown.NoFuelEnergy, WhyUnknown(NeedAt("mine", fuel is null ? world : world.Fuelled("truck", fuel))));
    }

    [Fact]
    public void Vehicles_with_different_fuels_make_the_need_unknown()
    {
        FuelNeed need = NeedAt("mine", RoundTripOf1200Metres()
            .Station("mine", "a")
            .Vehicle("coal", "a", "b").Fuelled("coal", Coal).Record("mine", "coal", secondsBetweenDocks: 120)
            .Vehicle("compacted", "a", "b").Fuelled("compacted", CompactedCoal).Record("mine", "compacted", secondsBetweenDocks: 120));

        Assert.Equal(FuelNeedUnknown.DifferentFuels, WhyUnknown(need));
    }

    [Fact]
    public void A_station_with_another_fuel_in_its_slot_than_its_vehicles_makes_the_need_unknown()
    {
        FuelNeed need = NeedAt("mine", RoundTripOf1200Metres()
            .Station("mine", "a").InSlot("mine", CompactedCoal)
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("mine", "truck", secondsBetweenDocks: 120));

        Assert.Equal(FuelNeedUnknown.DifferentFuels, WhyUnknown(need));
    }

    [Fact]
    public void A_station_where_no_vehicle_can_refuel_has_no_need()
    {
        VehiclePathLayout layout = RoundTripOf1200Metres()
            .Station("no fuel", "a", canRefuel: false).Station("no vehicles", "c")
            .Vehicle("truck", "a", "b").Fuelled("truck", Coal)
            .Record("no fuel", "truck", secondsBetweenDocks: 120)
            .Build();

        Assert.Empty(FuelNeeds.Of(layout));
    }

    [Theory]
    [InlineData(VehicleType.FactoryCart, new[] { "a", "b" })]
    [InlineData(VehicleType.Truck, new[] { "a" })]
    public void A_vehicle_that_drives_without_fuel_or_has_nowhere_to_drive_to_needs_none(VehicleType type, string[] stops)
    {
        VehiclePathLayout layout = RoundTripOf1200Metres()
            .Station("mine", "a")
            .Vehicle("vehicle", type, stops)
            .Record("mine", "vehicle", secondsBetweenDocks: 120)
            .Build();

        Assert.Empty(FuelNeeds.Of(layout));
    }

    private static VehiclePathLayoutBuilder RoundTripOf1200Metres() => new VehiclePathLayoutBuilder()
        .Path("there", "a", "b", virtualMetres: 700)
        .Path("back", "b", "a", virtualMetres: 500)
        .Energy(Coal, 300)
        .Energy(CompactedCoal, 630);

    private static FuelNeed.Known KnownNeedAt(string station, VehiclePathLayoutBuilder world) => Assert.IsType<FuelNeed.Known>(NeedAt(station, world));

    private static FuelNeedUnknown WhyUnknown(FuelNeed need) => Assert.IsType<FuelNeed.NotKnown>(need).Why;

    private static FuelNeed NeedAt(string station, VehiclePathLayoutBuilder world) =>
        Assert.Single(FuelNeeds.Of(world.Build()), need => need.Station.Id == VehiclePathLayoutBuilder.Id(station));
}
