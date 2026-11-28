using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>A case's world as the API stores it: the snapshot, and its analysis (ADR-0017).</summary>
internal sealed record CaseWorld(SnapshotDocument Snapshot, AnalysisDocument Analysis);
