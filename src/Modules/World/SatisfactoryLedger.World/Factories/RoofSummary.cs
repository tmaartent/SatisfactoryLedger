using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.Foundations;

namespace SatisfactoryLedger.World.Factories;

internal sealed record RoofSummary(double Height, double Underside, IReadOnlyList<int> Slabs)
{
    public static RoofSummary? Of(Roof? roof) => roof is null ? null : new(FoundationsResponse.HeightOf(roof.Height), FoundationsResponse.HeightOf(roof.Underside), roof.Slabs);
}
