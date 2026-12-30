using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.Foundations;

namespace SatisfactoryLedger.World.Factories;

internal sealed record FloorSummary(int Number, double Height, IReadOnlyList<int> Slabs, IReadOnlyList<string> Buildings)
{
    public static IReadOnlyList<FloorSummary> AllOf(FloorsOfAFactory floors) =>
    [
        .. floors.FromTheBottomUp.Select((floor, below) => new FloorSummary(
            below + 1, FoundationsResponse.HeightOf(floor.Height), floor.Slabs, [.. floor.Buildings.Select(building => building.Id)])),
    ];
}
