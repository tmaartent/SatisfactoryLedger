using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile.Tests;

internal static class TestWorldSave
{
    private static readonly Lazy<SavedWorld> Saved = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/Development.sav");
        return SaveFileReader.Read(file);
    });

    public static SavedWorld Save => Saved.Value;

    private static readonly Lazy<SavedWorld> WithGenerators = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/Generators.sav");
        return SaveFileReader.Read(file);
    });

    public static SavedWorld GeneratorsSave => WithGenerators.Value;

    private static readonly Lazy<SavedWorld> PipeTests = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/PipeTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    public static SavedWorld PipeTestWorldSave => PipeTests.Value;

    private static readonly Lazy<SavedWorld> TruckTests = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/TruckTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    public static SavedWorld TruckTestWorldSave => TruckTests.Value;

    private static readonly Lazy<SavedWorld> RailTests = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/RailTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    public static SavedWorld RailTestWorldSave => RailTests.Value;

    public static readonly BuildableId BufferOnNetworkZero = Id("Build_PipeStorageTank_C_2147399611");

    public static readonly BuildableId NuclearPlant = Id("Build_GeneratorNuclear_C_2147427188");
    public static readonly BuildableId CoalGenerator = Id("Build_GeneratorCoal_C_2147408929");
    public static readonly BuildableId FuelGenerator = Id("Build_GeneratorFuel_C_2147379250");

    public static BuildableId Id(string name) => BuildableId.Of($"Persistent_Level:PersistentLevel.{name}");

    public static readonly BuildableId Miner = Id("Build_MinerMk1_C_2147339296");
    public static readonly BuildableId SmelterA = Id("Build_SmelterMk1_C_2147301226");
    public static readonly BuildableId SmelterB = Id("Build_SmelterMk1_C_2147301500");
    public static readonly BuildableId ConstructorC = Id("Build_ConstructorMk1_C_2147291547");
    public static readonly BuildableId ConstructorD = Id("Build_ConstructorMk1_C_2147275293");
    public static readonly BuildableId Packager = Id("Build_Packager_C_2147260704");
    public static readonly BuildableId WaterExtractor = Id("Build_WaterPump_C_2147271168");
    public static readonly BuildableId Sink = Id("Build_ResourceSink_C_2147282188");
    public static readonly BuildableId FirstBelt = Id("Build_ConveyorBeltMk1_C_2147317296");
    public static readonly BuildableId Lift = Id("Build_ConveyorLiftMk1_C_2147312952");
    public static readonly BuildableId Splitter = Id("Build_ConveyorAttachmentSplitter_C_2147304077");
    public static readonly BuildableId SmartSplitter = Id("Build_ConveyorAttachmentSplitterSmart_C_2147286684");
    public static readonly BuildableId BeltIntoContainer = Id("Build_ConveyorBeltMk1_C_2147276358");
    public static readonly BuildableId Pipeline = Id("Build_Pipeline_C_2147257932");
    public static readonly BuildableId CleanPipeline = Id("Build_PipelineMK2_NoIndicator_C_2147257019");
    public static readonly BuildableId FreightPlatformUnloading = Id("Build_TrainDockingStation_C_2147427754");
    public static readonly BuildableId FreightPlatformLoading = Id("Build_TrainDockingStation_C_2147409101");
    public static readonly BuildableId DronePort = Id("Build_DroneStation_C_2147399058");
    public static readonly BuildableId TruckStationUnloading = Id("Build_TruckStation_C_2147469334");
    public static readonly BuildableId TruckStationLoading = Id("Build_TruckStation_C_2147458005");
    public static readonly BuildableId ScrewContainer = Id("Build_StorageContainerMk2_C_2147456833");
    public static readonly BuildableId PriorityMerger = Id("Build_ConveyorAttachmentMergerPriority_C_2147471421");
    public static readonly BuildableId FluidTruckStationUnloading = Id("Build_FluidTruckStation_C_2147469813");
    public static readonly BuildableId FluidTruckStationLoading = Id("Build_FluidTruckStation_C_2147456504");
    public static readonly BuildableId FluidPlatform = Id("Build_TrainDockingStationLiquid_C_2147387476");
    public static readonly BuildableId FluidBuffer = Id("Build_PipeStorageTank_C_2147459415");

    public static T Get<T>(BuildableId id) where T : SavedBuildable =>
        Assert.IsType<T>(Assert.Single(Save.Buildables, buildable => buildable.Id == id));
}
