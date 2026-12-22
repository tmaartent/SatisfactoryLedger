using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public sealed record VehiclePathShapes(IReadOnlyList<VehiclePathShape> Paths)
{
    private const int DecimalsOfACentimetre = 2;

    public static VehiclePathShapes Of(Wire.VehiclePathLayoutDocument? document) =>
        document is null ? new VehiclePathShapes([]) : Of(DocumentToVehiclePathLayout.LayoutOf(document));

    internal static VehiclePathShapes Of(VehiclePathLayout layout)
    {
        Dictionary<BuildableId, (int Number, bool Unused)> networkOf = layout.Networks
            .SelectMany((network, number) => network.Paths.Select(path => (path.Id, Network: (number, layout.IsUnused(network)))))
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        HashSet<BuildableId> inIntersections = [.. layout.IntersectionGroups.SelectMany(group => group.Paths)];
        return new VehiclePathShapes(
        [
            .. layout.Paths.Select(path => new VehiclePathShape(
                path.Id.Id,
                path.Type.As<Wire.VehiclePathType>(),
                networkOf[path.Id].Number,
                networkOf[path.Id].Unused,
                path.Legacy,
                inIntersections.Contains(path.Id),
                [.. path.Verdicts.Select(verdict => new Wire.PathVerdictDocument(verdict.For.As<Wire.VehicleType>(), verdict.Verdict, Math.Round(verdict.VirtualLengthMetres, DecimalsOfACentimetre)))],
                [.. path.Curve.Select(point => new CurvePointShape(RailShapes.Answered(point.Location), RailShapes.Answered(point.ArriveTangent), RailShapes.Answered(point.LeaveTangent)))])),
        ]);
    }
}
