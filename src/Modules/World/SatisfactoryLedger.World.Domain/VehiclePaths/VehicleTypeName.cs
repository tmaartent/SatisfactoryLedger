namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehicleTypeName
{
    extension(VehicleType type)
    {
        public string Name => type switch
        {
            VehicleType.Truck => "Truck",
            VehicleType.FluidTruck => "Fluid truck",
            VehicleType.Tractor => "Tractor",
            VehicleType.Explorer => "Explorer",
            VehicleType.FactoryCart => "Factory cart",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a vehicle type."),
        };
    }
}
