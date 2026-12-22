using SatisfactoryLedger.World.Domain.VehiclePaths;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Tests;

public class VehiclePathKindsTests
{
    public static TheoryData<Type, Type> Twins => new()
    {
        { typeof(VehiclePathType), typeof(Wire.VehiclePathType) },
        { typeof(VehicleType), typeof(Wire.VehicleType) },
        { typeof(VehicleLegProblem), typeof(Wire.VehicleLegProblem) },
    };

    [Theory]
    [MemberData(nameof(Twins))]
    public void Every_type_the_vehicle_path_layout_knows_is_in_its_document_by_the_same_name(Type layout, Type wire)
    {
        Assert.Equal(Enum.GetNames(layout).Order(StringComparer.Ordinal), Enum.GetNames(wire).Order(StringComparer.Ordinal));
    }
}
