using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;

using SatisfactoryLedger.World.Domain.Rails;

using static SatisfactoryLedger.World.Tests.TestRails;
using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

public class RailKindsTests
{
    private const string KindTextsOfVersion4 = "BC19F08F4B8E82C9";

    public static TheoryData<Type, Type> Twins => new()
    {
        { typeof(SignalKind), typeof(Wire.SignalKind) },
        { typeof(PlatformKind), typeof(Wire.PlatformKind) },
        { typeof(CarKind), typeof(Wire.CarKind) },
        { typeof(LegProblem), typeof(Wire.LegProblem) },
        { typeof(RailRiskSite), typeof(Wire.RailRiskSite) },
        { typeof(TrainRiskSite), typeof(Wire.TrainRiskSite) },
        { typeof(TrainRiskKind), typeof(Wire.TrainRiskKind) },
        { typeof(RailDesignRiskKind), typeof(Wire.RailDesignRiskKind) },
        { typeof(TrainRiskOrder), typeof(Wire.TrainRiskOrder) },
        { typeof(RailDesignRiskOrder), typeof(Wire.RailDesignRiskOrder) },
    };

    [Theory]
    [MemberData(nameof(Twins))]
    public void Every_kind_the_rail_rules_know_is_in_the_rails_document_and_result_by_the_same_name(Type rules, Type wire)
    {
        Assert.Equal(Enum.GetNames(rules).Order(StringComparer.Ordinal), Enum.GetNames(wire).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_trains_cars_are_stored_under_the_name_they_had_as_vehicles_so_no_stored_version_moves()
    {
        var standing = new Wire.TrainStandingResult("signal", 0, [], [], [new Wire.CarDocument("car", Wire.CarKind.Locomotive, false)]);

        string json = JsonSerializer.Serialize(standing, SimulationJson.Options);

        Assert.Contains("\"vehicles\":[", json, StringComparison.Ordinal);
    }

    [Fact]
    public void The_stored_kind_texts_change_only_with_a_raise_of_the_rails_result_version()
    {
        Wire.RailsResult stored = RailsOf(Document with { Rails = null });
        string texts = string.Join(
            '\n',
            stored.RailDesignRisks.Kinds.Select(kind => $"{kind.Kind}|{kind.Title}|{kind.Summary}|{kind.Source}|{kind.SourceUrl}")
                .Concat(stored.TrainRisks.Kinds.Select(kind => $"{kind.Kind}|{kind.Title}|{kind.Summary}|{kind.Source}|{kind.SourceUrl}")));

        Assert.Equal((4, KindTextsOfVersion4), (Wire.RailsResult.CurrentVersion, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texts)))[..16]));
    }
}
