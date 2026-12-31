using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Factories;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-W3")]
[Trait("Rule", "BR-W4")]
[Trait("Rule", "BR-W11")]
public class FactoryTracesTests
{
    private static StoredMachine Machine(string id) => StoredMachine.From(Document.Buildables.Single(buildable => buildable.Id == id));

    private static StoredFactory IronPlates() => new()
    {
        Id = Guid.CreateVersion7(),
        World = "Development",
        Name = "Iron plates",
        Machines = [Machine(SmelterA), Machine(SmelterB), Machine(ConstructorC)],
    };

    private static FactoryTrace Trace(SnapshotDocument snapshot, StoredFactory factory) => FactoryTraces.TraceAll(snapshot, foundations: null, [factory]).Single();

    [Fact]
    public void A_factory_traced_in_a_snapshot_lists_its_machines_with_their_class_and_recipe()
    {
        FactoryTrace trace = Trace(Document, IronPlates());

        Assert.True(trace.Traceable);
        Assert.Equal(
            [(ConstructorC, "Build_ConstructorMk1_C", "Recipe_IronPlate_C"), (SmelterA, "Build_SmelterMk1_C", "Recipe_IngotIron_C"), (SmelterB, "Build_SmelterMk1_C", "Recipe_IngotIron_C")],
            trace.Machines.Select(machine => (machine.Id, machine.ClassName, machine.Recipe)));
    }

    [Fact]
    public void A_machine_two_factories_have_is_owned_by_the_oldest_in_both_traces_whatever_their_names()
    {
        StoredFactory oldest = new() { Id = Guid.Parse("019ac000-0000-7000-8000-000000000001"), World = "Development", Name = "Zinc-free plates", Machines = [Machine(SmelterA), Machine(SmelterB)] };
        StoredFactory younger = new() { Id = Guid.Parse("019ac000-0000-7000-8000-000000000002"), World = "Development", Name = "Alpha ingots", Machines = [Machine(SmelterA)] };

        IReadOnlyList<FactoryTrace> traces = FactoryTraces.TraceAll(Document, foundations: null, [younger, oldest]);

        Assert.All(traces, trace => Assert.Equal(oldest.Id, trace.Machines.Single(machine => machine.Id == SmelterA).Owner));
    }

    [Fact]
    public void A_machine_only_one_factory_has_is_owned_by_that_factory()
    {
        StoredFactory plates = IronPlates();

        FactoryTrace trace = Trace(Document, plates);

        Assert.All(trace.Machines, machine => Assert.Equal(plates.Id, machine.Owner));
    }

    private static readonly string[] PackagersOnOnePipeNetwork = [Id("Build_Packager_C_2147126489"), Id("Build_Packager_C_2147104946")];

    private static readonly string[] JunctionsAndValvesOfThatNetwork =
    [
        Id("Build_PipelineJunction_T_C_2147125867"),
        Id("Build_PipelineJunction_T_C_2147141620"),
        Id("Build_Valve_C_2147101993"),
        Id("Build_Valve_C_2147114919"),
    ];

    private static FactoryTrace TraceInThePipeTestWorld(params string[] machines) => Trace(PipeTestWorld.Document, new StoredFactory
    {
        Id = Guid.Parse("019ac000-0000-7000-8000-000000000001"),
        World = "Pipe Test World",
        Name = "Packaging",
        Machines = [.. machines.Select(id => StoredMachine.From(PipeTestWorld.Document.Buildables.Single(buildable => buildable.Id == id)))],
    });

    [Fact]
    public void A_pipe_network_that_reaches_no_other_factory_gives_every_pipe_junction_and_valve_in_it_and_not_the_network_itself()
    {
        FactoryTrace trace = TraceInThePipeTestWorld(PackagersOnOnePipeNetwork);

        IReadOnlySet<string> network = PipeTestWorld.Document.PipeNetworks().Single(pipes => pipes.Contains(JunctionsAndValvesOfThatNetwork[0]));
        Assert.Subset(network.ToHashSet(StringComparer.Ordinal), JunctionsAndValvesOfThatNetwork.ToHashSet(StringComparer.Ordinal));
        Assert.Subset(trace.OwnLogistics.ToHashSet(StringComparer.Ordinal), network.ToHashSet(StringComparer.Ordinal));
        Assert.DoesNotContain(trace.OwnLogistics, id => id.StartsWith("PipeNetwork:", StringComparison.Ordinal));
    }

    [Fact]
    public void A_pipe_network_shared_with_a_machine_outside_the_factory_gives_none_of_its_pipes()
    {
        FactoryTrace trace = TraceInThePipeTestWorld(PackagersOnOnePipeNetwork[0]);

        IReadOnlySet<string> network = PipeTestWorld.Document.PipeNetworks().Single(pipes => pipes.Contains(JunctionsAndValvesOfThatNetwork[0]));
        Assert.DoesNotContain(trace.OwnLogistics, network.Contains);
    }

    [Fact]
    public void A_factory_traced_in_a_snapshot_lists_its_outputs_and_inputs_with_their_items()
    {
        FactoryTrace trace = Trace(Document, IronPlates());

        Assert.Equal(
            [("Build_StorageContainerMk2_C", (string?)null), ("Build_ConveyorBeltMk1_C", "Build_ResourceSink_C")],
            trace.Outputs.Select(output => (output.Inside.ClassName, output.Outside?.ClassName)).OrderBy(output => output.Item2, StringComparer.Ordinal));
        Assert.All(trace.Outputs, output => Assert.Equal(["Desc_IronPlate_C"], output.Items));
        ConnectionSummary input = Assert.Single(trace.Inputs);
        Assert.Equal(("Build_ConveyorBeltMk1_C", Miner), (input.Inside.ClassName, input.Outside?.Id));
        Assert.Equal(["Desc_OreIron_C"], input.Items);
    }

    [Fact]
    public void A_preview_of_chosen_machines_says_which_logistics_they_would_own_and_what_they_hand_over()
    {
        FactoryPreview preview = FactoryTraces.Preview(Document, [SmelterA, SmelterB, ConstructorC], analysis: null);

        Assert.Contains(BeltIntoContainer, preview.Logistics);
        Assert.Contains(preview.Outputs, output => output.Items.Contains("Desc_IronPlate_C"));
        Assert.Contains(preview.Inputs, input => input.Items.Contains("Desc_OreIron_C"));
    }

    [Trait("Rule", "BR-W3")]
    [Fact]
    public void A_preview_owns_the_same_pieces_as_the_factory_saved_from_it_the_pipes_in_the_middle_of_a_network_included()
    {
        FactoryPreview preview = FactoryTraces.Preview(PipeTestWorld.Document, PackagersOnOnePipeNetwork, analysis: null);

        Assert.Subset(preview.Logistics.ToHashSet(StringComparer.Ordinal), JunctionsAndValvesOfThatNetwork.ToHashSet(StringComparer.Ordinal));
        Assert.Equal(TraceInThePipeTestWorld(PackagersOnOnePipeNetwork).OwnLogistics, preview.Logistics);
    }

    [Fact]
    public void A_preview_of_ids_that_are_no_machines_owns_and_hands_over_nothing()
    {
        FactoryPreview preview = FactoryTraces.Preview(Document, [BeltIntoContainer, Id("Build_SmelterMk1_C_1")], analysis: null);

        Assert.Equal((0, 0, 0), (preview.Logistics.Count, preview.Outputs.Count, preview.Inputs.Count));
    }

    [Fact]
    public void A_preview_says_per_item_what_leaves_and_arrives_now_by_the_stored_analysis()
    {
        FactoryPreview preview = FactoryTraces.Preview(Document, [SmelterA, SmelterB, ConstructorC], TestWorldAnalysis);
        Assert.Null(preview.Power);

        Assert.Equal([new PreviewItem("Desc_IronPlate_C", 15)], preview.Leaving);
        Assert.Equal("Desc_OreIron_C", Assert.Single(preview.Arriving).Item);
    }

    [Fact]
    public void A_preview_before_the_analysis_is_ready_names_the_items_without_rates()
    {
        FactoryPreview preview = FactoryTraces.Preview(Document, [SmelterA, SmelterB, ConstructorC], analysis: null);

        Assert.Equal([new PreviewItem("Desc_IronPlate_C", null)], preview.Leaving);
    }

    private static FoundationsDocument DecksAround(PositionDocument middle, params double[] heights) => new(UnknownToTheCatalog: false,
    [
        new FoundationClassDocument("Build_Foundation_8x1_01_C", CatalogFoundationShape.Flat, CatalogFoundationTop.Flat, CatalogFoundationSlope.None, 800, 800, 100, 0,
        [
            .. from height in heights
               from east in Enumerable.Range(-5, 11)
               from south in Enumerable.Range(-5, 11)
               select new FoundationPieceDocument(middle.X + (east * 800), middle.Y + (south * 800), height - 50, 0, 0, 0, 1),
        ]),
    ]);

    [Trait("Rule", "BR-W16")]
    [Fact]
    public void Only_the_factorys_own_lines_start_a_floor_and_a_line_shared_with_another_factory_leaves_the_deck_empty()
    {
        StoredFactory ingots = new() { Id = Guid.Parse("019ac000-0000-7000-8000-000000000001"), World = "Development", Name = "Ingots", Machines = [Machine(SmelterA), Machine(SmelterB)] };
        PositionDocument smelter = Document.Buildables.Single(buildable => buildable.Id == SmelterA).Position!;
        IReadOnlyList<string> own = Trace(Document, ingots).OwnLogistics;
        static PositionDocument Raised(PositionDocument position) => position with { Z = position.Z + 1000 };
        SnapshotDocument WithLinesHigherUp(Func<string, bool> raised) => Document with
        {
            Buildables = [.. Document.Buildables.Select(buildable => buildable.Curve is null || !raised(buildable.Id) ? buildable : buildable with
            {
                Curve = [.. buildable.Curve.Select(point => point with { Location = Raised(point.Location) })],
            })],
        };
        FoundationsDocument decks = DecksAround(smelter, smelter.Z, smelter.Z + 1000);

        Assert.Empty(FactoryTraces.TraceAll(WithLinesHigherUp(line => !own.Contains(line)), decks, [ingots]).Single().Floors);
        Assert.Equal([0, 1000], FactoryTraces.TraceAll(WithLinesHigherUp(own.Contains), decks, [ingots]).Single().Floors.Select(floor => Math.Round(floor.Height - smelter.Z)));
    }
}
