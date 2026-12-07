using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangementMachinesResponse(IReadOnlyList<ArrangedMachineResponse> Machines, IReadOnlyList<FootprintDocument> Footprints);
