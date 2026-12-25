using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

public class TruckStationsInTheFlowTests
{
    private static readonly ItemId IronOre = ItemId.Of("Desc_OreIron_C");

    private static BuildableId StationNamed(string name) => Assert.Single(Layout.Stations, station => station.Name == name).Id;

    [Fact]
    public void A_truck_station_in_the_flow_gets_what_the_belts_into_it_carry_without_its_fuel()
    {
        Assert.Equal([IronOre], TruckStationsInTheFlow.Of(Document)[StationNamed("IO IN")].BeltsBring);
    }

    [Fact]
    public void The_fuel_every_refuelling_vehicle_burns_is_not_the_cargo_of_a_station_with_an_empty_slot()
    {
        BuildableId station = StationNamed("IO IN");
        SnapshotDocument emptySlot = Document with
        {
            Buildables = [.. Document.Buildables.Select(buildable => buildable.Id == station.Id ? buildable with { Burns = [] } : buildable)],
        };

        Assert.Equal([IronOre], TruckStationsInTheFlow.Of(emptySlot)[station].BeltsBring);
    }

    [Fact]
    public void What_waits_before_a_sorting_splitter_is_not_brought_to_a_truck_station()
    {
        string into = StationNamed("IO IN").Id;
        HashSet<string> lastLines = [.. Document.Connections.Where(connection => connection.To == into).Select(connection => connection.From)];
        SnapshotDocument sorting = Document with
        {
            Buildables =
            [
                .. Document.Buildables.Select(buildable => lastLines.Contains(buildable.Id) && buildable.Role == BuildableDocumentRole.Logistics
                    ? buildable with { SortRules = [new SortRuleDocument(0, SortRuleKind.Any)] }
                    : buildable),
            ],
        };

        Assert.Empty(TruckStationsInTheFlow.Of(sorting)[StationNamed("IO IN")].BeltsBring);
    }

    [Fact]
    public void What_a_pipe_into_a_truck_station_holds_is_not_brought_but_what_lies_behind_it_is()
    {
        ItemId water = ItemId.Of("Desc_Water_C");
        string into = StationNamed("IO IN").Id;
        BuildableDocument line = Document.Buildables.First(buildable =>
            buildable.Role == BuildableDocumentRole.Logistics && Document.Connections.Any(connection => connection.From == buildable.Id && connection.To == into));
        BuildableDocument pipe = line with { Id = "pipe into IO IN", Kind = LogisticsKind.Pipe, Contents = new Dictionary<string, decimal> { [water.Id] = 5m } };
        BuildableDocument behind = line with { Id = "belt behind the pipe", Contents = new Dictionary<string, decimal> { ["Desc_Coal_C"] = 3m } };
        SnapshotDocument piped = Document with
        {
            Buildables = [.. Document.Buildables, pipe, behind],
            Connections = [.. Document.Connections, new ConnectionDocument(pipe.Id, into), new ConnectionDocument(behind.Id, pipe.Id)],
        };

        IReadOnlySet<ItemId> brought = TruckStationsInTheFlow.Of(piped)[StationNamed("IO IN")].BeltsBring;

        Assert.DoesNotContain(water, brought);
        Assert.Contains(ItemId.Of("Desc_Coal_C"), brought);
    }

    [Fact]
    public void A_truck_station_off_the_belts_and_pipes_is_not_in_the_flow()
    {
        Assert.False(TruckStationsInTheFlow.Of(Document).ContainsKey(StationNamed("E1 BUILT BEFORE")));
    }
}
