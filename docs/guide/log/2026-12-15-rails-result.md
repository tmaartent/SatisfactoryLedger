# 2026-12-15 · Rails: one computation from the rails document to the rails result

#311 of spec #310. A prefactor: the rails, rail-design-risks and train-risk answers are now made in three hops, **snapshot → rails document → rails result → answer**, so that #313 can move the middle hop into the analysis service and store its result. The answers are unchanged: the recorded answers, the API contract (`api/openapi.json`) and the rail tests' assertions are the same.

**Design:** the computation lives in the new `World.Results` library (ADR-0018 keeps the service off the snapshot document; `World.Results` refs only `World.Domain` and `World.Contracts`). Its interface is one static method, `RailsResult.Compute(RailsDocument)`. The documents are in `World.Contracts/Rails`. The old `SnapshotRails` and `SnapshotRailDesignRisks` are gone: their rule calls moved into `RailResults`, their decoration (kind titles, sources, order, counts) into the two mappings from the result to the HTTP answers.

## What was built

- **`World.Contracts/Rails`** (no references, like the flow network):
  - `RailsDocument(Version, RailLayoutDocument? Layout)`, `CurrentVersion = 1`. A null `Layout` is a snapshot imported before rails were read. `RailLayoutDocument` is the snapshot's rail part (tracks, joins, signals, stations, buffer stops, trains), positions in cm, the lists that older imports lack still nullable.
  - `RailsResult(Version, HoldsRails, Tracks, Signals, Stations, BufferStops, Switches, Trains, TrainRisksNotChecked, RailDesignRisks, RailDesignRisksNotChecked)`, `CurrentVersion = 1`: everything the three answers hold, rounded as they answer it, in metres.
  - Own copies of the eight rail enums (`SignalKind`, `PlatformKind`, `VehicleKind`, `LegProblem`, `RailRiskSite`, `TrainRiskSite`, `TrainRiskKind`, `RailDesignRiskKind`), since Contracts can't see the domain.
- **`World.Results`:**
  - `RailResults.cs`: `extension(RailsResult) { static Compute(RailsDocument) }`. Works out the layout, the train risks (BR-A27) and the rail design risks (BR-A26) once, and gives the whole result.
  - `DocumentToLayout.cs` (internal): the rails document as the domain's `RailLayout` (cm to m).
  - `SameKind.cs`: `kind.As<TOther>()`, an enum to its twin of the same name.
- **`World`:**
  - `Rails/SnapshotToRailsDocument.cs`: `RailsDocument.From(SnapshotDocument)`. #313's internal GET will serve this.
  - `Rails/RailsResultToResponse.cs`, `Rails/RailsResultToDesignRisks.cs`: `RailsResponse.From(result)` and `RailDesignRisksResponse.From(result)`, adding each kind's title, summary, source and order from `TrainRiskKinds`/`RailDesignRiskKinds`, and the counts.
  - `RailEndpoints` answers through `Compute`.
- **Tests** (World tests): `RailsTests`, `RailDesignRisksTests`, `RailTestWorldDesignRisksTests` and `RailTestWorldTrainRisksTests` now go through `TestRails.RailsOf(snapshot)` = `RailsResult.Compute(RailsDocument.From(snapshot))`, keeping their assertions (on the result's types and wire enums). The four tests about kind titles, order and "not checked" still read the answer, `RailsResponse.From(RailsOf(…))`, since that decoration is the answer's. `RailTestWorld.Layout` comes from `DocumentToLayout` (internals visible to World tests). New: `RailKindsTests`, one row per enum pair, so a kind added to the domain and not to the contracts fails a test rather than an import.

## Technical choices to overrule

- **The library is `World.Results`** (decided by the orchestrator for spec #310): not `World.Simulation`, which only the service may reference (ADR-0026), and not `World.Domain`, which would then see wire documents.
- **The rails document is a copy of the snapshot's rail part, in cm, with `Layout` null for no rails**, rather than a document in metres or a `HoldsRails` flag next to empty lists.
- **The result stores only what isn't static:** the reasons a kind wasn't checked, not each kind's title, summary, source and order; those come from the domain's kind tables when answering, so rewording a title needs no new version. A train's risk count and a design-risk kind's count are counted when answering too.
- **Enums map by name** (`SameKind.As<T>()`, guarded by `RailKindsTests`) rather than one `switch` per enum and direction, which would be about 90 arms.
- **The rails answer now works out the rail design risks too**, and the rail-design-risks answer the train risks: one computation gives both. Each answer is slower on a big world until #313 stores the result (worked out once per snapshot).
- **One design-risk number for pipes and rails:** after merging #312, the rail risks' numbers are `Contracts.Pipes.DesignRiskNumberDocument`, made by `PipeResults.NumberOf` and answered through `DesignRiskNumber.From`. The rails' own copy (`RiskNumberResult` and its `NumberOf`) and #312's leftover `SnapshotDesignRisks` were deleted. The rails contracts therefore use a type from the pipes namespace.
- **No `ToJson`/`FromJson` yet** on the two documents: nothing calls them until #313 sends them over HTTP and stores them.

## .NET notes

- **Two static extension blocks with the same method clash.** `extension(RailsResponse) { static From(RailsResult) }` and `extension(RailDesignRisksResponse) { static From(RailsResult) }` in one static class fail with CS0111: each compiles to a plain static method `From(RailsResult)` on the containing class, and the receiver type isn't part of the signature. Java's static methods have the same rule; the way out is a class per extension (`RailsResultToResponse`, `RailsResultToDesignRisks`).
- **A `using` alias loses to a namespace of the same name.** Inside `namespace SatisfactoryLedger.World.Results`, `using Domain = SatisfactoryLedger.World.Domain.Rails;` doesn't win: name lookup finds `SatisfactoryLedger.World.Domain` through the enclosing namespace first, so `Domain.SignalKind` fails. The repo's `Wire = …Contracts.Rails` alias has no such twin. Java has no aliases at all; TypeScript's `import * as X` has no namespace lookup to collide with.
