# 2026-12-16 · The rail review's fixes

The code review's findings on PR #353, the spec *Deepening the rail modules* (#343). Branch `fix/343-review`, from the integration branch `feat/343-deepening-rail-modules`. Nothing visible changes.

## What was built

- **A train's risks are stored with it (#347).** `TrainResult` (`World.Contracts/Rails/TrainResult.cs`) gains `RiskIndexes`, the places of its risks in the family's `TrainRisks.Risks`, and `RiskCount`. `RailResults.Compute` works them out once, from a lookup of train to risk index; `RailsResultToResponse` only copies: it maps the indexed risks and the stored count, and no longer filters the family's list per train on every request. Still result version 2: main has only ever stored version 1, and sees the finished branch. The wire (`TrainResponse`, `api/openapi.json`) is unchanged, so the answers weren't recorded again.
- **The v17 round trip reads old JSON (#344).** `Fixtures/RailTestWorldSnapshotV17.json` is the Rail Test World's snapshot as `origin/main`'s own rail records wrote it (a throwaway test run on main, detached in this worktree). The test reads it and asserts its rails are written back as the same JSON string, not just an equal tree.
- **Pipe risks on the map (#349).** `pipe-risks-on-the-map.spec.ts` tests the head-lift reload: the first answer is a 202, `whenAnalysed`'s 2-second poll runs on fake timers, and the world map is loaded a second time once the risks are stored; answered at once, it is loaded once. *Links each risk to its piece on the map* is back in `map-page.spec.ts`.
- **Rail design journey (#352).** Hidden unused risks drawing no signal red, and hiding a picked one letting go of it, is its own test in `web/e2e/rail-design.spec.ts`, keeping the `rail-design-unused-hidden` shot. The journey's title says the toggle is off "each time the page is opened", since it survives switching tabs.
- **Smaller ones:** `RailRiskKindRanking.InOrder` is private (the tests read the order from the report the ranking makes); `RailResults.Stored(...)` is `ReportDocumentOf(...)`; `RailLayout.TracksById` is the one track lookup, used by `PassingLaneRoom`, `JunctionTraffic`, `Signalling`, `StructuralDeadlocks` and `StopRisks`.
- **BR-A24** now says the domain names each count in the singular and the plural and keeps the one its count needs. "Not checked" per family was already in BR-A26 and BR-A27.

## .NET points

| C# / .NET | Java / Spring |
|---|---|
| **`ILookup<TKey, TValue>`** (`ToLookup`): a read-only multimap; a missing key gives an empty sequence, never an exception. | Guava's `ImmutableListMultimap`, or `Collectors.groupingBy` without the null check. |
| **`IReadOnlyDictionary<K, V>`** exposed over a private `Dictionary`: callers can look up but not add. | Returning `Collections.unmodifiableMap(map)`. |

## Design

- `RailLayout` owns the track lookup; the rules ask it instead of each building their own. Deletion test: delete `TracksById` and five dictionaries come back.
- `RailResults` owns which risks are a train's; the HTTP mapping is a copy, as it is for every other stored field.

## Technical choices to overrule

- **Indexes, not ids:** a train risk has no id of its own, so a train keeps the indexes of its risks in the stored list.
- **`RiskCount` stored beside the indexes**, as the finding asked, though it always equals their number.
- **The fixture is the whole v17 snapshot** (261 KB, nearly all rails), so the test reads a real stored snapshot rather than splicing old rails into a new one.
- **`ReportDocumentOf`** rather than `ToDocument`, after the file's other `…Of` steps.
- **`Checked` / `NotChecked` kept:** no clearly better name fits.
- **`TracksById`** as a read-only dictionary rather than a `TrackOf(id)` method, so the call sites' `ContainsKey` and indexer stay as they were. `RailLayout.FloodOf` keeps its own lookup: it is static and runs before the layout is built.
- **The links test sits in the map page spec**, not the module's: the page turns the links on (`[partsLinkToPlace]="true"`), and `pipeRisksOnTheMap` makes no links.
- **The red step for #347's test** was a compile error (the field didn't exist yet); the reload test was checked red by taking out the reload.
