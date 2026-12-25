using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

internal static class GameClasses
{
    private static readonly HashSet<string> Machines =
    [
        "Build_SmelterMk1_C", "Build_FoundryMk1_C", "Build_ConstructorMk1_C", "Build_AssemblerMk1_C",
        "Build_ManufacturerMk1_C", "Build_OilRefinery_C", "Build_Packager_C", "Build_Blender_C",
        "Build_HadronCollider_C", "Build_Converter_C", "Build_QuantumEncoder_C",
    ];

    private static readonly HashSet<string> Providers =
    [
        "Build_MinerMk1_C", "Build_MinerMk2_C", "Build_MinerMk3_C",
        "Build_OilPump_C", "Build_WaterPump_C", "Build_FrackingExtractor_C",
    ];

    private static readonly Dictionary<string, BuildableKind> Kinds = new(StringComparer.Ordinal)
    {
        ["Build_ResourceSink_C"] = BuildableKind.Sink,
        ["Build_Portal_C"] = BuildableKind.EndConsumer,
        ["Build_AlienPowerBuilding_C"] = BuildableKind.EndConsumer,
        ["Build_CentralStorage_C"] = BuildableKind.Uploader,
        ["Build_TrainDockingStation_C"] = BuildableKind.Station,
        ["Build_TrainDockingStationLiquid_C"] = BuildableKind.Station,
        ["Build_TruckStation_C"] = BuildableKind.Station,
        ["Build_FluidTruckStation_C"] = BuildableKind.Station,
        ["Build_DroneStation_C"] = BuildableKind.Station,
        ["Build_GeneratorCoal_C"] = BuildableKind.Generator,
        ["Build_GeneratorFuel_C"] = BuildableKind.Generator,
        ["Build_GeneratorNuclear_C"] = BuildableKind.Generator,
        ["Build_GeneratorBiomass_Automated_C"] = BuildableKind.Generator,
    };

    public static BuildableKind KindOf(string className) =>
        Kinds.TryGetValue(className, out BuildableKind kind) ? kind
        : TryLogisticsKindOf(className) switch
        {
            LogisticsKind.Belt or LogisticsKind.Lift => BuildableKind.BeltOrLift,
            LogisticsKind.Pipe => BuildableKind.Pipe,
            _ => BuildableKind.Other,
        };

    private static readonly HashSet<string> Unsupported = [];

    private static readonly HashSet<string> FluidPortIsOutput = ["Build_Converter_C"];

    public static BuildableRole RoleOf(string className)
    {
        if (Machines.Contains(className))
        {
            return BuildableRole.Machine;
        }

        if (Providers.Contains(className))
        {
            return BuildableRole.Provider;
        }

        BuildableKind kind = KindOf(className);
        if (kind is BuildableKind.Sink or BuildableKind.EndConsumer or BuildableKind.Uploader or BuildableKind.Generator)
        {
            return BuildableRole.Consumer;
        }

        if (kind == BuildableKind.Station)
        {
            return BuildableRole.Station;
        }

        if (Unsupported.Contains(className))
        {
            return BuildableRole.Unsupported;
        }

        return TryLogisticsKindOf(className) is null ? BuildableRole.Unknown : BuildableRole.Logistics;
    }

    public static string? StockInventoryOf(string className) =>
        KindOf(className) == BuildableKind.Station ? (IsDronePort(className) ? "OutputInventory" : "inventory")
        : className.StartsWith("Build_StorageContainer", StringComparison.Ordinal) ? "StorageInventory"
        : null;

    public static string? LoadingInventoryOf(string className) =>
        className == "Build_DroneStation_C" ? "InputInventory" : StockInventoryOf(className);

    public static int? PortIndexOf(string portName, string className)
    {
        string? prefix = TryLogisticsKindOf(className) switch
        {
            LogisticsKind.Splitter => "Output",
            LogisticsKind.Merger => "Input",
            _ => null,
        };

        return prefix is not null && portName.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(portName.AsSpan(prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number)
                ? number - 1
                : null;
    }

    public static SortRule SortRuleOf(int output, string itemClass) => itemClass switch
    {
        "Desc_Wildcard_C" => new SortRule(output, SortRuleKind.Any),
        "Desc_AnyUndefined_C" => new SortRule(output, SortRuleKind.AnyUndefined),
        "Desc_Overflow_C" => new SortRule(output, SortRuleKind.Overflow),
        "Desc_None_C" => new SortRule(output, SortRuleKind.None),
        _ => new SortRule(output, SortRuleKind.Item, ItemId.Of(itemClass)),
    };

    public const string PipeNetworkClass = "PipeNetwork";

    public static bool IsDronePort(string className) => className == "Build_DroneStation_C";

    public static bool IsDrone(string className) => className == "BP_DroneTransport_C";

    public const string DronePortCargoInput = "Input1";

    public static string? FuelInventoryOf(string className) =>
        className is "Build_DroneStation_C" or "Build_TruckStation_C" or "Build_FluidTruckStation_C" ? "FuelInventory" : null;

    public static string FuelPortOf(bool fluidTruckStation) => fluidTruckStation ? "FuelInput0" : "Input0";

    public static bool StocksLitres(string className) =>
        className is "Build_TrainDockingStationLiquid_C" or "Build_FluidTruckStation_C";

    public const string PumpOutletPort = "Connection1";

    public static bool IsPump(string className) => className is "Build_PipelinePump_C" or "Build_PipelinePumpMk2_C";

    public static bool IsValve(string className) => className == "Build_Valve_C";

    public static string? FixedResourceOf(string className) => className == "Build_WaterPump_C" ? "Desc_Water_C" : null;

    public static LogisticsKind LogisticsKindOf(string className) =>
        TryLogisticsKindOf(className) ?? throw new ArgumentException($"{className} is not logistics", nameof(className));

    public static LogisticsKind? TryLogisticsKindOf(string className) => className switch
    {
        _ when className.StartsWith("Build_ConveyorBeltMk", StringComparison.Ordinal) => LogisticsKind.Belt,
        _ when className.StartsWith("Build_ConveyorLiftMk", StringComparison.Ordinal) => LogisticsKind.Lift,
        _ when className.StartsWith("Build_ConveyorAttachmentSplitter", StringComparison.Ordinal) => LogisticsKind.Splitter,
        _ when className.StartsWith("Build_ConveyorAttachmentMerger", StringComparison.Ordinal) => LogisticsKind.Merger,
        _ when className.StartsWith("Build_StorageContainer", StringComparison.Ordinal) => LogisticsKind.StorageContainer,
        "Build_IndustrialTank_C" or "Build_PipeStorageTank_C" => LogisticsKind.FluidBuffer,
        _ when className.StartsWith("Build_PipelineJunction", StringComparison.Ordinal) => LogisticsKind.PipeJunction,
        "Build_Pipeline_C" or "Build_Pipeline_NoIndicator_C" or "Build_PipelineMK2_C" or "Build_PipelineMK2_NoIndicator_C"
            or "Build_PipelinePump_C" or "Build_PipelinePumpMk2_C" or "Build_Valve_C" => LogisticsKind.Pipe,
        _ => null,
    };

    public static Port DirectionOf(string portName, string className) => portName switch
    {
        "ConveyorAny0" => Port.In,
        "ConveyorAny1" => Port.Out,
        "FGPipeConnectionFactory" => FluidPortIsOutput.Contains(className) || Providers.Contains(className) ? Port.Out : Port.In,
        _ when StartsWithAny(portName, "Input", "ConveyorInput", "PipeInput", "PipeFactoryInput", "FuelInput") => Port.In,
        _ when StartsWithAny(portName, "Output", "PipeOutput", "PipeFactoryOutput") => Port.Out,
        _ when StartsWithAny(portName, "PipelineConnection", "Connection") => Port.Undirected,
        _ => throw new ArgumentException($"Port {portName} of {className} has no known direction", nameof(portName)),
    };

    private static bool StartsWithAny(string value, params string[] prefixes) =>
        prefixes.Any(prefix => value.StartsWith(prefix, StringComparison.Ordinal));
}