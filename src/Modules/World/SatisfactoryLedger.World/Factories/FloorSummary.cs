using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.Foundations;

namespace SatisfactoryLedger.World.Factories;

internal sealed record FloorSummary(int Number, double Height, double Underside, IReadOnlyList<int> Slabs, IReadOnlyList<string> Buildings)
{
    public static IReadOnlyList<FloorSummary> AllOf(FloorsOfAFactory floors) =>
    [
        .. floors.FromTheBottomUp.Select((floor, below) => new FloorSummary(
            below + 1, FoundationsResponse.HeightOf(floor.Height), FoundationsResponse.HeightOf(floor.Underside), floor.Slabs, [.. floor.Buildings.Select(building => building.Id)])),
    ];
}
