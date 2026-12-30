using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Factories;
using SatisfactoryLedger.World.Contracts.Analysis;

using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-W2")]
public class GeneratorFactoryTests
{
    private static readonly StoredFactory Power = new()
    {
        Id = Guid.CreateVersion7(),
        World = "Development",
        Name = "Power",
        Machines = [StoredMachine.From(WithGenerators.Buildables.Single(buildable => buildable.Id == NuclearPlant))],
    };

    private static readonly FactoryAnalysisResponse Analysis = SnapshotAnalysis.ForFactory(
        WithGenerators, Power, WithGeneratorsAnalysis, [Power])!;

    [Fact]
    public void A_factory_of_a_nuclear_plant_is_traced_with_the_plant_as_its_machine()
    {
        FactoryTrace trace = FactoryTraces.TraceAll(WithGenerators, foundations: null, [Power]).Single();

        Assert.True(trace.Traceable);
        Assert.Equal([NuclearPlant], trace.Machines.Select(machine => machine.Id));
        Assert.Empty(trace.Missing);
    }

    [Fact]
    public void Its_generators_are_its_generator_findings()
    {
        Assert.Equal([NuclearPlant], Analysis.Generators.Select(generator => generator.Id));
    }

    [Fact]
    public void Its_preview_while_choosing_says_what_power_it_makes_as_an_output()
    {
        FactoryPreview preview = FactoryTraces.Preview(
            WithGenerators, [NuclearPlant], WithGeneratorsAnalysis);

        Assert.Equal(new FactoryPower(2500, 2500), preview.Power);
    }

    [Fact]
    public void It_says_what_power_it_makes_now_and_at_100_percent()
    {
        Assert.Equal(new FactoryPower(2500, 2500), Analysis.Power);
    }

    [Fact]
    public void The_waste_its_plant_leaves_is_its_output()
    {
        FactoryOutput waste = Assert.Single(Analysis.Output);
        Assert.Equal(("Desc_NuclearWaste_C", 10.0, 10.0), (waste.Item, waste.Now, waste.AtFullSpeed));
    }

    [Fact]
    public void A_factory_without_generators_makes_no_power()
    {
        StoredFactory plates = new()
        {
            Id = Guid.CreateVersion7(),
            World = "Development",
            Name = "Iron plates",
            Machines = [.. new[] { SmelterA, SmelterB, ConstructorC }.Select(id => StoredMachine.From(Document.Buildables.Single(buildable => buildable.Id == id)))],
        };

        Assert.Null(SnapshotAnalysis.ForFactory(Document, plates, TestWorldAnalysis, [plates])!.Power);
    }
}
