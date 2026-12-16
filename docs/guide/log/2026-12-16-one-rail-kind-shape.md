# 2026-12-16 · One rail kind shape in the domain

Ticket #346 of spec #343 (slice 3, first half; card 1). Rail design risks and train risks are now built on one kind shape in the domain. Nothing visible changes: the stored rail result and both rail answers are the same, and storing the shape is #347.

## What was built

In `World.Domain/Rails/`:

- **`RailRiskKindRow<TOrder>`** (title, summary, source, order, source link) replaces `RailDesignRiskKindRow` and `TrainRiskKindRow`. `RailDesignRiskKinds.Of` and `TrainRiskKinds.Of` return it over their own order enum; the kinds, texts and orders stay per family. Pipe kinds (`DesignRiskKindRow`) are untouched.
- **`RailRiskKindRanking<TKind, TOrder>`**, the one kind ranking. Built from a family's `Of`, it holds the kinds `InOrder` (by order, then by kind) and makes a family's report: `Checked(risks, withinAKind)` ranks the risks by kind and counts each kind's risks; `NotChecked(because)` gives every kind with no risks and the reason. Each family has one: `RailDesignRiskKinds.Ranking`, `TrainRiskKinds.Ranking`.
- **`RailRiskReport<TKind, TRisk>`** replaces `RailDesignRiskReport` and `TrainRiskReport`: `NotCheckedBecause` for the whole family (null when checked; no `Checked` flag yet, since nothing in `src/` would read it before #347), `Kinds` (each kind in order with its count) and `Risks`.
- **`IRailRisk<TKind>`**: `RailDesignRisk` and `TrainRisk` say they have a `Kind`, which is what the ranking needs from a risk.
- **The finders** use the shared ranking. `RailDesignRisks.Find` passes its tie-break within a kind (by the buildable a risk sits at, ordinal); `TrainRisks.Find` passes none, so train risks stay as found (LINQ's `OrderBy` is stable).
- **Train risk kinds carry a count.** A train risk is found once with all its trains, so a wait cycle shared by two trains counts once. The count isn't stored or answered yet (#347).
- **"Not checked" is set where the snapshot is read**, in `RailResults.Compute`: without rails both families are not checked because the snapshot doesn't hold the rails; without trains the train risks are not checked because the trains weren't read. The `WithoutRails` / `WithoutTrains` statics are gone. `Compute` still stores the per-kind not-checked lists, in kind order, so the stored result is unchanged.
- `TrainRiskReport.Of(train)` became an extension member on `RailRiskReport<TrainRiskKind, TrainRisk>` in `TrainRisks`, so `risks.Of(train)` reads as before.
- The two answers (`RailsResultToDesignRisks`, `RailsResultToResponse`) read `Ranking.InOrder` and the generic row; #347 replaces them with plain copies.

Tests: a wait cycle counts once for its kind (`WaitCycleTests`), each rail design kind counts its risks and the whole family is checked (`RailDesignRisksTests`, `TrainRisksTests`). The domain tests of the `WithoutRails` / `WithoutTrains` statics went with them; not checked is tested where it's now set, by the result tests (`World.Tests/RailsTests`, `RailDesignRisksTests`).

## .NET points worth noticing

- **Generic records with an enum constraint.** `RailRiskKindRow<TOrder> where TOrder : struct, Enum` is Java's `record RailRiskKindRow<O extends Enum<O>>`. Unlike Java, generics aren't erased: `RailRiskKindRow<RailDesignRiskOrder>` and `RailRiskKindRow<TrainRiskOrder>` are two runtime types, and `Enum.GetValues<TKind>()` works inside the generic class without passing a `Class<TKind>` token as Java would.
- **A generic interface on a positional record.** `record TrainRisk(…) : IRailRisk<TrainRiskKind>` is satisfied by the record's own `Kind` parameter, which becomes a public property; a Java record implementing an interface with `kind()` works the same way.
- **`CountBy` (.NET 9)** counts a sequence by key in one call, `Collectors.groupingBy(…, counting())` in Java.
- **An extension member on a closed generic type.** `extension(RailRiskReport<TrainRiskKind, TrainRisk> report) { … Of(Train train) }` adds `Of` only to train risk reports; a rail design report has no `Of`. Java has nothing like it; you'd write a static helper.

## Design

- The concept lives in `World.Domain/Rails`, the module that already owns the kinds and finders. Its interface changes for the callers in `World.Results` and `World` only in the type names.
- Deletion test: deleting `RailRiskKindRanking` puts the ranking, counting and not-checked report back into each family, twice, which is what card 1 removed. `IRailRisk<TKind>` exists only so the ranking can read a risk's kind; a `Func<TRisk, TKind>` would do the same at each call.

## Technical choices to overrule

- **The ranking makes the report** (`Checked` / `NotChecked` on `RailRiskKindRanking`) instead of the report having its own factories: the report needs the kinds in order, which only the ranking has, and CA1000 rules out statics on the generic report.
- **The report lists every kind even when not checked**, each with count 0, so a caller reads the kinds the same way either way.
- **The tie-break is an `IComparer<TRisk>`**, passed by rail design risks; train risks pass none and keep the order found.
- **`IRailRisk<TKind>`** instead of passing a kind selector to each call.
- **Kind counts have no `src/` reader yet**: `RailRiskKindCount.Count` is read only by tests until #347 stores it, which the ticket asks for; flagged against the "every member has a `src/` caller" standard.
- **The not-checked reasons stay constants on the kind tables** (`RailDesignRiskKinds.NotCheckedWithoutRails`, `TrainRiskKinds.NotCheckedWithoutTrains`); `Compute` picks them.
- **The domain tests of the two not-checked statics were deleted**, not moved: the result tests already cover both reasons.
