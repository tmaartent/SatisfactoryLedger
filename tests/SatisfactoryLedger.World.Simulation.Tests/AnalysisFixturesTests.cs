using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Simulation;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.Tests;

namespace SatisfactoryLedger.World.Simulation.Tests;

public class AnalysisFixturesTests
{
    public static TheoryData<string> Fixtures() => [TestWorldSnapshot.TestWorldAnalysisFixture, TestWorldSnapshot.WithGeneratorsAnalysisFixture];

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void A_test_worlds_stored_analysis_is_what_the_solver_computes(string fixture)
    {
        SnapshotDocument snapshot = fixture == TestWorldSnapshot.TestWorldAnalysisFixture ? TestWorldSnapshot.Document : TestWorldSnapshot.WithGenerators;
        string computed = AnalysisDocument.Compute(snapshot.ToFlowNetwork()).ToJson();
        if (Environment.GetEnvironmentVariable("REGENERATE_ANALYSIS_FIXTURES") == "1")
        {
            File.WriteAllText(
                Path.Combine(Source(), "..", "SatisfactoryLedger.World.Tests", fixture),
                JsonNode.Parse(computed)!.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
            return;
        }

        Assert.True(
            File.Exists(fixture) && AnalysisDocument.FromJson(File.ReadAllText(fixture)).ToJson() == computed,
            $"{fixture} is not what the solver computes now: run these tests with REGENERATE_ANALYSIS_FIXTURES=1, and look at the diff");
    }

    private static string Source([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}
