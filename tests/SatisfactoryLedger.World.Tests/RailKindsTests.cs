using SatisfactoryLedger.World.Domain.Rails;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

public class RailKindsTests
{
    public static TheoryData<Type, Type> Twins => new()
    {
        { typeof(SignalKind), typeof(Wire.SignalKind) },
        { typeof(PlatformKind), typeof(Wire.PlatformKind) },
        { typeof(VehicleKind), typeof(Wire.VehicleKind) },
        { typeof(LegProblem), typeof(Wire.LegProblem) },
        { typeof(RailRiskSite), typeof(Wire.RailRiskSite) },
        { typeof(TrainRiskSite), typeof(Wire.TrainRiskSite) },
        { typeof(TrainRiskKind), typeof(Wire.TrainRiskKind) },
        { typeof(RailDesignRiskKind), typeof(Wire.RailDesignRiskKind) },
    };

    [Theory]
    [MemberData(nameof(Twins))]
    public void Every_kind_the_rail_rules_know_is_in_the_rails_document_and_result_by_the_same_name(Type rules, Type wire)
    {
        Assert.Equal(Enum.GetNames(rules).Order(StringComparer.Ordinal), Enum.GetNames(wire).Order(StringComparer.Ordinal));
    }
}
