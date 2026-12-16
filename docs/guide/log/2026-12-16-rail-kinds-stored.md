# 2026-12-16 · Rail risk kinds stored, result version 2

Ticket #347 of spec #343 (slice 3, second half; card 2, decided in #335). The rail result now stores everything its two answers show, and the answers only copy it, as the pipe answer does. Nothing visible changes; the two rail answers change shape, and `RailsResult.CurrentVersion` goes from 1 to 2, so old rail results are worked out again on their first view.

## What was built

**Stored result** (`World.Contracts/Rails/`):

- **`RailRiskKindDocument<TKind, TOrder>`**: one generic kind document (kind, title, summary, source, source link, order, count), behind both families. A rail kind carries no checked of its own (#335).
- **`RailRiskReportResult<TKind, TOrder, TRisk>`**: a family's stored report, { `NotCheckedBecause` (null when checked); its kinds in order; its risks }. It matches the domain's `RailRiskReport` from #346.
- `RailsResult` holds `TrainRisks` and `RailDesignRisks` as two such reports. `TrainRisksNotChecked`, `RailDesignRisksNotChecked` and their records are gone, and so is `TrainResult.Risks`: a train risk is stored once, on the family, with every train it is found on.
- New Contracts enums `RailDesignRiskOrder` and `TrainRiskOrder`, the domain's twins, guarded by `RailKindsTests`' name check.
- `CurrentVersion = 2`.

**Store time** (`World.Results/RailResults.cs`): one generic `Stored(report, rowOf, riskOf)` turns a domain report into its stored report; Domain → Contracts happens only here. The domain's `TrainRisks.Of(train)` extension lost its last caller and went.

**Answers** (`World/Rails/`):

- **`RailRiskKindResponse<TKind, TOrder>`**, one generic kind response, replaces `RailDesignRiskKindResponse` and `TrainRiskKindResponse`. The kind responses and the risk responses now carry the Contracts kinds, sites and orders.
- `RailsResultToDesignRisks` and `RailsResultToResponse` copy the stored kinds and risks: no kind table lookups, no counting, no `.As<Domain>()` for risks or kinds.
- Not checked moved from each kind to the answer: `RailDesignRisksResponse.NotCheckedBecause`, `RailsResponse.TrainRisksNotCheckedBecause`. Train risk kinds now carry their count on the wire too.
- A train's risks in the answer are the family's risks that name that train, in the family's order.

**Web** (`web/src/app/world/rails/`): `rail-kind.ts` holds the one rail kind type, `RailKind<Kind, Order>`, and the one way to look a risk's kind up, `kindOf(kinds, risk)`. The Rail design tab groups its risks with it, the Trains tab finds a risk's title and summary with it. Both tabs read not checked from the answer: the Rail design tab from `report().notCheckedBecause`, the Trains tab from a new `notChecked` input, bound in `map-page.html` (one line). Specs follow the new shape.

**Recording**: recorded again; `recording-diff` named only the six rail answers, and the paths that changed are exactly the agreed ones: kinds lose `checked` and `notCheckedBecause`, train risk kinds gain `count`, and each answer gains its family's `notCheckedBecause` (null). The page tests pass with no screenshot changed. `web/e2e/rails.spec.ts`'s hand-made "no rails" answer gained the not-checked reason.

**Docs**: BR-A26 and BR-A27 say "not checked" is per family; the review's card 2 is marked done; two primer rows; the primer row on `TrainRisks.Of` went with it.

Tests: `RailsTests` and `RailDesignRisksTests` test the stored reports (kinds in order with texts, source link and count; not checked with why, for both reasons) and that both answers copy the stored kinds (a stored title the tables don't have comes through) and say why they weren't checked. `RailKindsTests` pins the stored kind texts to the version: a SHA-256 of every kind's title, summary, source and link, first 16 hex digits, asserted with `RailsResult.CurrentVersion`, so a text changed without a version raise fails. `WorldRailsApiTests` stores a version 1 rail result and checks that its first view answers 202, and that it is then answered with neither family not checked. The Rail Test World train risk tests read a train's risks through the answer.

## .NET points worth noticing

- **A generic record as a stored document.** `RailRiskReportResult<TKind, TOrder, TRisk>` serialises with System.Text.Json like any record; nothing about the type arguments is written, and `RailsResult`'s closed property types tell the reader what to build. In Jackson a generic field of a typed class works the same way; only a generic root needs a `TypeReference`.
- **A generic response in OpenAPI.** ASP.NET Core 10 writes one schema per closed type, named `RailRiskKindResponseOfTrainRiskKindAndTrainRiskOrder`. The generated TypeScript gets two interfaces; the web's own `RailKind<Kind, Order>` covers both structurally, which Java's nominal types couldn't do.
- **A generic method with an extension call on a type parameter.** `kind.Kind.As<TWireKind>()` works on a `TKind : struct, Enum` because the constraint lets the value convert to `System.Enum`, which `As` extends. Java's `<K extends Enum<K>>` gives you `name()` the same way.
- **Type arguments written out.** `TWireKind` and `TWireOrder` appear in no parameter of `Stored<…>(report, rowOf, riskOf)`, only in its return type, so C# can't infer them, and the two family overloads spell out all six once. Java infers a method's type arguments from the assignment target; C# never does.

## Design

- The stored shape lives in `World.Contracts`, the answers in `World`, as ADR-0037 puts them. The answers' interface is now a plain copy; the deep part (ranking, counting, texts) stays in the domain and runs once, at store time.
- Deletion test: deleting `RailRiskKindDocument`/`RailRiskReportResult` puts two kind documents and two not-checked lists back. Deleting `rail-kind.ts` puts a kind lookup back into each tab.

## Technical choices to overrule

- **A train risk is stored once, on the family; each train's risks are picked out in the answer** (the family's risks naming that train, in order), instead of storing each train's risks a second time on `TrainResult`. The answer filters but looks nothing up and counts nothing from tables; the other way stores every shared risk twice or more, and the family's list would then have no reader.
- **Not checked is one nullable `NotCheckedBecause`** on the stored report and on each answer, with no separate `Checked` flag: null means checked.
- **The answers' not-checked fields are named `NotCheckedBecause`** (rail design risks answer) **and `TrainRisksNotCheckedBecause`** (rails answer), beside the kinds, not wrapped in a generic report response.
- **Names**: `RailRiskKindDocument` (as the spec calls it, after the pipes' `DesignRiskKindDocument`) and `RailRiskReportResult` (the stored rail records end in `Result`).
- **The source link is stored as a string** (`SourceUrl`, the absolute URI), as the answer sends it.
- **The pin is a 16-hex-digit SHA-256 prefix** asserted together with the version (64 bits, short enough to read in a failing test).
- **The version 1 API test stores a small version 1 JSON** (`{"version":1,"holdsRails":true,"trainRisksNotChecked":[]}`) rather than a full old result: the stored-result mechanism looks at the row's version, not its content.
- **The Rail design tab groups its risks with `kindOf`** rather than `risk.kind === kind.kind`, so both tabs share the one lookup.
- **The Trains tab takes not checked as an input of its own** (`notChecked`), rather than the whole rails answer.
- **The endpoint descriptions** now say each answer has its kinds with counts and why the family wasn't checked.
