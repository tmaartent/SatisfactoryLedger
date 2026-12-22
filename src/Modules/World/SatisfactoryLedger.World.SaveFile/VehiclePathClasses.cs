using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.SaveFile;

internal static class VehiclePathClasses
{
    public static VehiclePathType? PathTypeOf(string className) => className switch
    {
        "Build_VehiclePath_Universal_C" => VehiclePathType.Universal,
        "Build_VehiclePath_Truck_C" => VehiclePathType.Truck,
        "Build_VehiclePath_Tractor_C" => VehiclePathType.Tractor,
        "Build_VehiclePath_Explorer_C" => VehiclePathType.Explorer,
        "Build_VehiclePath_FactoryCart_C" => VehiclePathType.FactoryCart,
        _ => null,
    };

    public static bool IsPathNode(string className) => className.StartsWith("Build_VehiclePathNode_", StringComparison.Ordinal);

    public static bool? IsFluidStation(string className) => className switch
    {
        "Build_TruckStation_C" => false,
        "Build_FluidTruckStation_C" => true,
        _ => null,
    };

    public static bool IsStationIdentifier(string className) => className == "FGDockingStationIdentifier";

    public static bool IsVehicleIdentifier(string className) => className == "FGWheeledVehicleIdentifier";

    public static VehicleType? VehicleTypeOf(string className) => className switch
    {
        "BP_Truck_C" => VehicleType.Truck,
        "BP_FluidTruck_C" => VehicleType.FluidTruck,
        "BP_Tractor_C" => VehicleType.Tractor,
        "BP_Explorer_C" => VehicleType.Explorer,
        "BP_Golfcart_C" or "BP_GolfcartGold_C" => VehicleType.FactoryCart,
        _ => null,
    };

    public static VehicleType? JudgedTypeOf(string presetClassName) => presetClassName switch
    {
        "VehiclePathPreset_Truck" => VehicleType.Truck,
        "VehiclePathPreset_Tractor" => VehicleType.Tractor,
        "VehiclePathPreset_Explorer" => VehicleType.Explorer,
        "VehiclePathPreset_FactoryCart" => VehicleType.FactoryCart,
        _ => null,
    };
}
