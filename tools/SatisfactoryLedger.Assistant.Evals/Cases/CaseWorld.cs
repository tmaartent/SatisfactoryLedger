using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

internal sealed record CaseWorld(SnapshotDocument Snapshot, AnalysisDocument Analysis);
