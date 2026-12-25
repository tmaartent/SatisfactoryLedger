using SatisfactoryLedger.World.Domain;

using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Maths.Vector;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

using PointInMetres = SatisfactoryLedger.World.Domain.Rails.PointInMetres;
using Vector4 = SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;
using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedDronesTests
{
    private const string RocketFuel = "Desc_PackagedRocketFuel_C";
    private const string Home = LevelPath + "Build_DroneStation_C_1";
    private const string Hub = LevelPath + "Build_DroneStation_C_2";

    [Fact]
    public void A_drone_port_has_its_name_its_place_and_the_way_it_faces()
    {
        ActorObject port = Port(Home);
        port.Position = new Vector3(100, 200, 300);
        port.Rotation = new Vector4(0, 0, 0.70710678f, 0.70710678f);

        SavedDronePort read = Assert.Single(Read(port, Info(Home, name: "Iron Hub")).Ports);

        Assert.Equal((BuildableId.Of(Home), "Build_DroneStation_C", "Iron Hub"), (read.Id, read.ClassName, read.Name));
        Assert.Equal(new PointInMetres(1, 2, 3), read.Place);
        Assert.Equal(90, read.Yaw, 3);
    }

    [Fact]
    public void A_drone_port_without_belts_is_read_too()
    {
        SavedDronePort read = Assert.Single(Read(Port(Home), Info(Home)).Ports);

        Assert.Equal((null, null), (read.FuelBelt, read.CargoBelt));
    }

    [Fact]
    public void A_drone_port_tells_the_belt_that_brings_its_fuel_from_the_one_that_brings_its_cargo()
    {
        SavedDronePort read = Assert.Single(Read(
            Port(Home),
            Info(Home),
            Input(Home + ".Input0", LevelPath + "Build_ConveyorBeltMk1_C_1"),
            Input(Home + ".Input1", LevelPath + "Build_ConveyorBeltMk1_C_2")).Ports);

        Assert.Equal((Id("Build_ConveyorBeltMk1_C_1"), Id("Build_ConveyorBeltMk1_C_2")), (read.FuelBelt, read.CargoBelt));
    }

    [Fact]
    public void A_drone_port_has_the_fuel_in_its_slot_and_what_it_has_to_send_but_not_what_arrived()
    {
        SavedDronePort read = Assert.Single(Read(
            Port(Home),
            Info(Home),
            Inventory(Home + ".FuelInventory", RocketFuel, 100),
            Inventory(Home + ".InputInventory", "Desc_IronPlate_C", 400),
            Inventory(Home + ".OutputInventory", "Desc_ModularFrame_C", 50)).Ports);

        Assert.Equal([RocketFuel], read.FuelInSlot);
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronPlate_C"] = 400 }, read.ToSend);
    }

    [Fact]
    public void A_drone_port_has_a_power_line_when_a_wire_is_on_its_connection()
    {
        SavedDrones read = Read(
            Port(Home), Info(Home), PowerConnection(Home, LevelPath + "Build_PowerLine_C_1"),
            Port(Hub), Info(Hub), PowerConnection(Hub));

        Assert.True(PortOf(read, Home).HasPowerLine);
        Assert.False(PortOf(read, Hub).HasPowerLine);
    }

    [Fact]
    public void A_drone_port_is_paired_with_the_port_its_drone_flies_to()
    {
        ActorObject hub = Port(Hub);
        hub.Position = new Vector3(300_000, 400_000, 20_000);

        SavedDrones read = Read(Port(Home), Info(Home, pairedWith: Hub, tripSeconds: 300), hub, Info(Hub));

        Assert.Equal(new SavedDroneRoute(BuildableId.Of(Hub), 5_000, 300), PortOf(read, Home).Route);
    }

    [Fact]
    public void A_drone_port_without_a_pairing_has_no_route()
    {
        SavedDrones read = Read(Port(Home), Info(Home), Port(Hub), Info(Hub, pairedWith: Home));

        Assert.Null(PortOf(read, Home).Route);
    }

    [Fact]
    public void The_drone_port_of_the_test_world_gets_its_fuel_and_its_cargo_on_belts_of_their_own()
    {
        SavedDronePort port = Assert.Single(Save.Drones.Ports);

        Assert.Equal((DronePort, "Arlanda"), (port.Id, port.Name));
        Assert.Equal([RocketFuel], BroughtBy(port.FuelBelt!));
        Assert.Equal(["Desc_IronPlateReinforced_C"], BroughtBy(port.CargoBelt!));
        Assert.Empty(Save.Drones.Drones);
    }

    [Fact]
    public void A_drone_belongs_to_its_home_port_and_burns_a_fuel()
    {
        SavedDrone read = Assert.Single(ReadWithBothPorts(Drone(fuel: RocketFuel, energyLeft: 68_264.81f)).Drones);

        Assert.Equal((Id("BP_DroneTransport_C_1"), BuildableId.Of(Home), RocketFuel), (read.Id, read.Home, read.Fuel));
    }

    [Fact]
    public void A_drone_without_a_fuel_can_have_energy_left()
    {
        SavedDrone read = Assert.Single(ReadWithBothPorts(Drone(fuel: null, energyLeft: 66_174.58f)).Drones);

        Assert.Null(read.Fuel);
        Assert.Equal(new Dictionary<string, decimal> { [RocketFuel] = 66_174.58m }, read.EnergyLeftMegajoules);
    }

    [Fact]
    public void A_drone_that_circles_a_port_until_it_may_dock_is_queueing_there()
    {
        SavedDrone read = Assert.Single(ReadWithBothPorts(Drone(active: RequestDocking("SFlyToQueueLocation", seconds: 594.95966f))).Drones);

        Assert.Equal(new SavedQueueing(BuildableId.Of(Hub), 594.96m), read.Queueing);
    }

    [Fact]
    public void A_drone_that_comes_down_to_dock_is_not_queueing()
    {
        SavedDrone read = Assert.Single(ReadWithBothPorts(Drone(active: RequestDocking("SDescendToDockingLocation", seconds: 3.8967f))).Drones);

        Assert.Null(read.Queueing);
    }

    [Fact]
    public void A_drone_still_on_its_way_to_a_port_is_not_queueing()
    {
        SavedDrone read = Assert.Single(ReadWithBothPorts(Drone(queued: RequestDocking("STravelToQueueLocation", seconds: 0))).Drones);

        Assert.Null(read.Queueing);
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void A_drone_whose_home_port_the_save_does_not_hold_is_left_out()
    {
        SavedDrones read = Read(Port(Hub), Info(Hub), Drone());

        Assert.Empty(read.Drones);
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void A_drone_that_asks_to_dock_at_a_port_the_save_does_not_hold_is_not_queueing()
    {
        SavedDrone read = Assert.Single(Read(Port(Home), Info(Home), Drone(active: RequestDocking("SFlyToQueueLocation", seconds: 60))).Drones);

        Assert.Null(read.Queueing);
    }

    private static IEnumerable<string> BroughtBy(BuildableId belt) => Get<SavedLogistics>(belt).Contents!.Keys;

    private static SavedDrones Read(params ComponentObject[] objects) => DronesFromSave.Of(SavedObjects(objects));

    private static SavedDrones ReadWithBothPorts(ActorObject drone) => Read(Port(Home), Info(Home), Port(Hub), Info(Hub), drone);

    private static SavedDronePort PortOf(SavedDrones drones, string path) => Assert.Single(drones.Ports, port => port.Id.Id == path);

    private static ActorObject Port(string path) => new()
    {
        TypePath = "/Game/FactoryGame/Buildable/Factory/DroneStation/Build_DroneStation.Build_DroneStation_C",
        ObjectReference = Reference(path),
        Components = [Reference(path + ".PowerConnection")],
        Properties = [Link("mInfo", InfoOf(path))],
    };

    private static ComponentObject Info(string port, string name = "", string? pairedWith = null, float? tripSeconds = null)
    {
        List<Property> properties = [Link("mStation", port), new TextProperty { Name = "mBuildingTag", Value = name }];
        if (pairedWith is not null)
        {
            properties.Add(Link("mPairedStation", InfoOf(pairedWith)));
        }

        if (tripSeconds is float seconds)
        {
            properties.Add(new ArrayProperty
            {
                Name = "mLatestDroneTrips",
                Property = new ArrayStructProperty { Values = [new ArrayProperties { Values = [new FloatProperty { Name = "TripDuration", Value = seconds }] }] },
            });
        }

        return new() { TypePath = "/Script/FactoryGame.FGDroneStationInfo", ObjectReference = Reference(InfoOf(port)), Properties = properties };
    }

    private static ActorObject Drone(string? fuel = RocketFuel, float energyLeft = 0, DroneStationAction? active = null, DroneStationAction? queued = null) => new()
    {
        TypePath = "/Game/FactoryGame/Buildable/Factory/DroneStation/BP_DroneTransport.BP_DroneTransport_C",
        ObjectReference = Reference(LevelPath + "BP_DroneTransport_C_1"),
        Properties =
        [
            Link("mHomeStation", Home),
            .. fuel is null ? Array.Empty<Property>() : [new NameProperty { Name = "mActiveFuelName", Value = fuel }],
            new ArrayProperty { Name = "mFuelData", Property = new ArrayStructProperty { Values = [Energy("Desc_Battery_C", 0), Energy(RocketFuel, energyLeft)] } },
        ],
        ExtraData = new DroneStationData { ActiveActions = active is null ? [] : [active], ActionQueue = queued is null ? [] : [queued] },
    };

    private static ArrayProperties Energy(string fuel, float megajoules) => new()
    {
        Values = [new NameProperty { Name = "FuelTypeName", Value = fuel }, new FloatProperty { Name = "EnergyLevel", Value = megajoules }],
    };

    private static DroneStationAction RequestDocking(string state, float seconds) => new()
    {
        Name = "DroneAction_RequestDocking",
        Properties =
        [
            Link("mStation", Hub),
            new EnumProperty { Name = "mCurrentState", Value = $"EDroneDockingRequestState::{state}" },
            new FloatProperty { Name = "mTotalQueueTime", Value = seconds },
        ],
    };

    private static string InfoOf(string port) => port + "_Info";

    private static ComponentObject Input(string path, string belt) => new()
    {
        TypePath = "/Script/FactoryGame.FGFactoryConnectionComponent",
        ObjectReference = Reference(path),
        Properties = [Link("mConnectedComponent", belt + ".ConveyorAny1")],
    };

    private static ComponentObject PowerConnection(string port, params string[] wires) => new()
    {
        TypePath = "/Script/FactoryGame.FGPowerConnectionComponent",
        ObjectReference = Reference(port + ".PowerConnection"),
        Properties = wires.Length == 0 ? [] : [References("mWires", wires)],
    };
}
