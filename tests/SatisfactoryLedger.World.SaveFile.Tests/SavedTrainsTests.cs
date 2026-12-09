using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedTrainsTests
{
    private const string Locomotive = "/Game/FactoryGame/Buildable/Vehicle/Train/Locomotive/BP_Locomotive.BP_Locomotive_C";

    private const string FreightWagon = "/Game/FactoryGame/Buildable/Vehicle/Train/Wagon/BP_FreightWagon.BP_FreightWagon_C";

    private static readonly string TrainPath = LevelPath + "BP_Train_C_1";

    private static readonly string TimetablePath = LevelPath + "FGRailroadTimeTable_1";

    private static readonly string CopperHill = LevelPath + "FGTrainStationIdentifier_1";

    private static readonly string CoalMine = LevelPath + "FGTrainStationIdentifier_2";

    private static Train ReadTrain(params ComponentObject[] objects) =>
        Assert.Single(SaveFileReader.RailsOf(SavedObjects(objects)).Trains);

    [Fact]
    public void The_test_worlds_hold_no_trains()
    {
        Assert.Equal((0, 0, 0), (TestWorldSave.Save.Rails.Trains.Count, TestWorldSave.GeneratorsSave.Rails.Trains.Count, TestWorldSave.PipeTestWorldSave.Rails.Trains.Count));
    }

    [Fact]
    public void A_train_has_its_name()
    {
        Train train = ReadTrain([.. TrainOf("Coal Express", "1"), Vehicle("1", Locomotive)]);

        Assert.Equal((BuildableId.Of(TrainPath), "Coal Express"), (train.Id, train.Name));
    }

    [Fact]
    public void A_trains_vehicles_are_in_order_from_the_first_with_their_kind_and_facing()
    {
        Train train = ReadTrain(
        [
            .. TrainOf("Coal Express", "1", "3"),
            Vehicle("1", Locomotive, behind: "2"),
            Vehicle("2", FreightWagon, inFront: "1", behind: "3"),
            Vehicle("3", Locomotive, inFront: "2", reversed: true),
        ]);

        Assert.Equal(
            [(VehicleKind.Locomotive, false), (VehicleKind.FreightWagon, false), (VehicleKind.Locomotive, true)],
            train.Vehicles.Select(vehicle => (vehicle.Kind, vehicle.FacesBackwards)));
    }

    [Fact]
    public void A_vehicle_coupled_back_to_front_still_takes_its_place_in_the_order()
    {
        Train train = ReadTrain(
        [
            .. TrainOf("Coal Express", "1", "3"),
            Vehicle("1", Locomotive, behind: "2"),
            Vehicle("2", FreightWagon, inFront: "3", behind: "1"),
            Vehicle("3", FreightWagon, inFront: "2"),
        ]);

        Assert.Equal(
            [VehiclePath("1"), VehiclePath("2"), VehiclePath("3")],
            train.Vehicles.Select(vehicle => vehicle.Id.Id));
    }

    [Fact]
    public void A_timetable_stops_at_the_train_station_identifiers_in_its_order()
    {
        Train train = ReadTrain([.. TrainOf("Coal Express", "1"), Vehicle("1", Locomotive), Timetable(CoalMine, CopperHill)]);

        Assert.Equal([BuildableId.Of(CoalMine), BuildableId.Of(CopperHill)], train.Timetable);
    }

    [Fact]
    public void A_train_without_a_timetable_has_no_stops()
    {
        Assert.Empty(ReadTrain([.. TrainOf("Coal Express", "1", timetable: false), Vehicle("1", Locomotive)]).Timetable);
    }

    private static string VehiclePath(string number) => LevelPath + "BP_Vehicle_C_" + number;

    private static ComponentObject[] TrainOf(string name, string first, string? last = null, bool timetable = true) =>
    [
        new ActorObject
        {
            TypePath = "/Game/FactoryGame/Buildable/Vehicle/Train/-Shared/BP_Train.BP_Train_C",
            ObjectReference = Reference(TrainPath),
            Properties =
            [
                new TextProperty { Name = "mTrainName", Value = name },
                new ObjectProperty { Name = "FirstVehicle", Value = Reference(VehiclePath(first)) },
                new ObjectProperty { Name = "LastVehicle", Value = Reference(VehiclePath(last ?? first)) },
                .. timetable ? [new ObjectProperty { Name = "TimeTable", Value = Reference(TimetablePath) }] : Array.Empty<Property>(),
            ],
        },
    ];

    private static ActorObject Vehicle(string number, string typePath, string? inFront = null, string? behind = null, bool reversed = false) => new()
    {
        TypePath = typePath,
        ObjectReference = Reference(VehiclePath(number)),
        Properties = reversed ? [new BoolProperty { Name = "mIsOrientationReversed", Value = 1 }] : [],
        ExtraData = new LocomotiveData
        {
            CargoObjects = [],
            Previous = Reference(inFront is null ? "" : VehiclePath(inFront)),
            Next = Reference(behind is null ? "" : VehiclePath(behind)),
        },
    };

    private static ActorObject Timetable(params string[] stations) => new()
    {
        TypePath = "/Script/FactoryGame.FGRailroadTimeTable",
        ObjectReference = Reference(TimetablePath),
        Properties =
        [
            new ArrayProperty
            {
                Name = "mStops",
                Property = new ArrayStructProperty
                {
                    Values = [.. stations.Select(station => new ArrayProperties { Values = [new ObjectProperty { Name = "Station", Value = Reference(station) }] })],
                },
            },
        ],
    };
}
