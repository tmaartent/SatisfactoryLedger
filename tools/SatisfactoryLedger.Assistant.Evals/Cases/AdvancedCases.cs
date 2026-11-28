using SatisfactoryLedger.Assistant.Explaining;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// Advanced cases (ADR-0035): real findings of the stored test worlds, read from their saves, with the analyses stored
/// beside them, which World.Simulation.Tests guards and writes anew (REGENERATE_ANALYSIS_FIXTURES). Never the owner's
/// live saves: a case must mean the same thing next month.
/// </summary>
internal static class AdvancedCases
{
    public static IReadOnlyList<EvalCase> All { get; } =
    [
        new(
            "test world: rod constructor",
            "In the test world (Development.sav), no belt brings the Iron Rod Constructor its Iron Ingot.",
            () => Stored("Fixtures/Development.sav", "Fixtures/TestWorldAnalysis.json"),
            "Build_ConstructorMk1_C",
            "Recipe_IronRod_C",
            HeldBack.Starved,
            [new("nothing brings it", "Iron Ingot")],
            Advanced: true),
        new(
            "test world: smelters",
            "In the test world, a Smelter can't get all its Iron Ingot away: the Constructor it feeds also takes from another Smelter.",
            () => Stored("Fixtures/Development.sav", "Fixtures/TestWorldAnalysis.json"),
            "Build_SmelterMk1_C",
            null,
            HeldBack.OutputBlocked,
            [new("supplied by others", "Iron Ingot")],
            Advanced: true),
        new(
            "generators: fuel generator",
            "In the test world with generators (Generators.sav), the Fuel-Powered Generator is short of Turbofuel: the Packager that unpacks it can't get its own output away.",
            () => Stored("Fixtures/Generators.sav", "Fixtures/WithGeneratorsAnalysis.json"),
            "Build_GeneratorFuel_C",
            null,
            HeldBack.Starved,
            [new("producer output blocked", "Turbofuel")],
            Advanced: true),
        new(
            "generators: turbofuel packager",
            "In the test world with generators, the Packager unpacking Turbofuel can get neither its Empty Canister nor its Turbofuel away: two starts.",
            () => Stored("Fixtures/Generators.sav", "Fixtures/WithGeneratorsAnalysis.json"),
            "Build_Packager_C",
            "Recipe_UnpackageTurboFuel_C",
            HeldBack.OutputBlocked,
            [new("nowhere to go", "Empty Canister"), new("nowhere to go", "Turbofuel")],
            Advanced: true),
    ];

    private static CaseWorld Stored(string save, string analysis)
    {
        static string Fixture(string path) => Path.Combine(AppContext.BaseDirectory, path);
        using FileStream file = File.OpenRead(Fixture(save));
        SnapshotDocument snapshot = SnapshotDocument.FromJson(SnapshotDocument.Create(SaveFileReader.Read(file), EvalCatalog.Catalog).ToJson());
        return new CaseWorld(snapshot, AnalysisDocument.FromJson(File.ReadAllText(Fixture(analysis))));
    }
}
