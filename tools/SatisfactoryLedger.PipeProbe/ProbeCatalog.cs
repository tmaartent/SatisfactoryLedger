using System.Globalization;
using System.Text.Json;

using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.Catalog.Domain.GameObjects;
using SatisfactoryLedger.Catalog.GameData.DocsFile;
using SatisfactoryLedger.Catalog.GameData.Translator;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

internal sealed record ProbeCatalog(CatalogCopy Copy, IReadOnlyDictionary<string, string> Names, IReadOnlyDictionary<string, double> PumpMaxLift)
{
    public static ProbeCatalog Load(string docsFile, string nodeTable)
    {
        using FileStream file = File.OpenRead(docsFile);
        var groups = SatisfactoryImporter.Import(file).GetAwaiter().GetResult();
        var items = SatisfactoryTranslator.TranslateToItems(groups).DistinctBy(item => item.Id).ToList();
        var recipes = SatisfactoryTranslator.TranslateToRecipes(groups).DistinctBy(recipe => recipe.Id).ToList();
        var buildables = SatisfactoryTranslator.TranslateToBuildables(groups);

        var copy = new CatalogCopy(
            [
                .. recipes.Select(recipe => new CatalogRecipe(
                    recipe.Id.Id, recipe.BuildingId.Id, recipe.CycleSeconds,
                    [.. recipe.Inputs.Select(input => new CatalogIngredient(input.ItemId.Id, input.Amount))],
                    [.. recipe.Outputs.Select(output => new CatalogIngredient(output.ItemId.Id, output.Amount))])),
            ],
            [.. SatisfactoryTranslator.TranslateToExtractors(groups).Select(extractor => new CatalogExtractor(extractor.Id.Id, extractor.AmountPerCycle, extractor.CycleSeconds))],
            [.. SatisfactoryTranslator.TranslateToTransportTiers(groups).Select(tier => new CatalogTransportTier(tier.Id.Id, tier.Capacity))],
            ReadNodes(nodeTable),
            [.. items.Select(item => new CatalogItem(item.Id.Id, item.Name, item.ItemForm == ItemForm.Fluid, item.StackSize, item.IsGas))],
            [],
            [
                .. SatisfactoryTranslator.TranslateToGenerators(groups).Select(generator => new CatalogGenerator(
                    generator.Id.Id, generator.PowerMegawatts, generator.SupplementalLitresPerMegajoule,
                    [
                        .. generator.Fuels.Select(fuel => new CatalogGeneratorFuel(
                            fuel.Fuel.Id, fuel.EnergyMegajoules, fuel.Supplemental?.Id, fuel.Byproduct?.Id, fuel.ByproductPerFuel)),
                    ])),
            ],
            null,
            [.. SatisfactoryTranslator.TranslateToStorages(groups).Select(storage => new CatalogStorage(storage.Id.Id, storage.Slots, storage.FluidCubicMetres))],
            [.. SatisfactoryTranslator.TranslateToPumps(groups).Select(pump => new CatalogPump(pump.Id.Id, pump.DesignHeadLiftMetres))]);

        Dictionary<string, string> names = new(StringComparer.Ordinal);
        foreach ((string id, string name) in items.Select(item => (item.Id.Id, item.Name))
                     .Concat(buildables.Select(buildable => (buildable.Id.Id, buildable.Name)))
                     .Concat(recipes.Select(recipe => (recipe.Id.Id, recipe.Name))))
        {
            names.TryAdd(id, name);
        }

        return new ProbeCatalog(copy, names, ReadMaxPressures(docsFile));
    }

    public string NameOf(string? className) => className is null ? "?" : Names.GetValueOrDefault(className, className);

    private static Dictionary<string, double> ReadMaxPressures(string docsFile)
    {
        using JsonDocument docs = JsonDocument.Parse(File.ReadAllText(docsFile));
        Dictionary<string, double> lifts = new(StringComparer.Ordinal);
        foreach (JsonElement entry in docs.RootElement.EnumerateArray().SelectMany(group => group.GetProperty("Classes").EnumerateArray()))
        {
            if (entry.TryGetProperty("mMaxPressure", out JsonElement pressure)
                && double.TryParse(pressure.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double metres) && metres > 0)
            {
                lifts.TryAdd(entry.GetProperty("ClassName").GetString()!, metres);
            }
        }

        return lifts;
    }

    private static List<CatalogResourceNode> ReadNodes(string nodeTable)
    {
        using JsonDocument table = JsonDocument.Parse(File.ReadAllText(nodeTable));
        return
        [
            .. table.RootElement.GetProperty("nodes").EnumerateArray().Select(node => new CatalogResourceNode(
                node.GetProperty("name").GetString()!,
                node.GetProperty("kind").GetString()!,
                node.GetProperty("resource").GetString()!,
                node.GetProperty("purity").GetString()!)),
        ];
    }
}
