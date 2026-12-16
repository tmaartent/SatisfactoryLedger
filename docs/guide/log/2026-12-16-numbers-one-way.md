# 2026-12-16 · Numbers written one way

Slice 7 of the spec *Deepening the rail modules* (#343), ticket #351; card 6 (#338). Branch `feat/351-numbers-one-way`, from `feat/352-rail-design-listing`, on the integration branch `feat/343-deepening-rail-modules`. **A visible change:** counts read count first on the pipe tab, the pipe popups, the Rail design tab and the Trains tab.

## What was built

- **Domain:** `DesignRiskNumber.Counted(count, one, many)` (`World.Domain/Pipes/DesignRiskNumber.cs`) makes a count with its name already in the right number. Every count maker uses it, each name with its singular: pipes `buffer(s) before it`, `pipe(s) only unpowered pumps lift`, `other source(s)`, `branch(es) with a valve` / `branch(es) without`; rail design `block signal(s)`, `path signal(s)`, `entry block signal(s)`, `block(s)`; trains `block(s)`, `train(s)`. Measures are unchanged.
- **Wire and stored results:** a count has no unit. `PipeResults.NumberOf` writes `null` instead of `"piece"`/`"pieces"`; `DesignRiskNumberDocument.Unit` and the response's `Unit` are `string?` (`api/openapi.json`: `unit` is `["null", "string"]`).
- **Versions:** the owner decided the pipe result drops the pieces too, so `PipeResult.CurrentVersion` goes from 1 to 2 and old pipe results are worked out again on their first view, as rails are. `RailsResult.CurrentVersion` stays 2; its pinned kind texts (`RailKindsTests`) didn't change, so the pin stands as it is.
- **Web:** one `numberText` (`web/src/app/world/risk-number.ts`) for the pipe tab, the pipe popups and both rail tabs: `3 buffers before it`, `gap: 2.5 m`. The copy in `design-risk-list.ts` and the two rail copies went. One `place(siteTitle, position)` (`web/src/app/world/rails/place.ts`) for both rail tabs, each keeping its site titles; a risk with no position reads "…, place not known (on no track the save still holds)" on both. Nothing reads a number named `blocks` for the site any more, and the Trains tab filters no number out: a wait cycle reads "Blocks at 2,773, -2,107 · 2 blocks · 2 trains", a ring of blocks "Stretch at 2,830, -1,896 · 3 blocks · 3 trains".
- **BR-A24** says how a count and a measure read.

## How

- Tests through the seams the spec named: the domain's rule tests (`SignalErrorTests`: one of each signal reads `1 block signal`, `1 path signal`); the stored results (`DesignRisksTests`: `1 pipe only unpowered pumps lift`, no unit; `RailTestWorldTrainRisksTests`: a wait cycle's counts with no unit, through the train risk response); over HTTP, `WorldPipesApiTests` gets *A version 1 pipe result is worked out again on its first view, its counts with no unit*, mirroring the rail version test. `numberText` and `place()` have their own specs as pure functions. The red step was skipped for the .NET tests: I changed the expected texts and the code in one go and ran them green, so their red is untested.
- Web specs updated: the pipe tab, the pipe risks on the map and the map page fixtures carry `unit: null`; the Rail design tab's ring test now names the ring by its site; the Trains tab's wait cycle test shows every number, and its no-place test checks the no-track text.
- **Recorded again** (`scripts/agent/record-e2e.sh`). The diff holds only number names and units, nothing else in any answer: rail design `block signals|piece` → `block signal|null`, `entry block signals|pieces` → `…|null`; rails `blocks|pieces`, `trains|pieces` → `null`; pipes `buffers before it|piece` → `buffer before it|null`, `branches with a valve|piece` → `branch with a valve|null`, and so on.
- **Page tests:** the expected texts moved (`Stretch at 2,830, -1,896`, `1 pipe only unpowered pumps lift`); the Trains journey now asserts a wait cycle's whole line; the pipe journey asserts the pump's count in its existing `kind-folds` view (the pipe tab's evidence); the Rail design journey adds one shot, `rail-design-numbers`, with the ring of blocks and the two-way stretches open.
- **A fix to #352's evidence:** `evidence-alike` found `rail-design-unused-hidden` within 6.0% of `rail-design-tab` on one device (the map box only). It now passes the tab as well as the map, where the two views differ (toggle off, counts back), and the pair is apart.

## Design

- **The module that owns the concept:** the domain's `DesignRiskNumber` owns the count's grammar (both forms, picked by the count); the web has none of its own. `numberText` sits in `world/` because pipes and rails share it; `place()` sits in `world/rails`, shared by the two rail tabs only.
- **Deletion test:** delete `numberText` and the three copies come back, each writing a count its own way. Delete `place()` and the two rail tabs say "no place" differently again. Both earn their place.

## .NET points

| C# / .NET | Java / Spring |
|---|---|
| **A static factory on a positional record** (`public static DesignRiskNumber Counted(…) => new(…)`): the record keeps its generated constructor, `Equals` and `with`, and the factory is just a named way in. | A static factory on a Java `record`, e.g. `List.of`. |
| **`string?` on a record parameter** makes `unit` required yet nullable in the OpenAPI document and `(string \| null)` in the generated client (primer, *Nullable, yet required*). | A `@Nullable` field that Jackson still writes as `null`. |

## Technical choices to overrule

- **`Counted(count, one, many)`** as the domain's one way to make a count, rather than storing both forms and picking at store time: the server still sends the name in its number, and the domain holds the grammar.
- **Where the shared web code lives:** `world/risk-number.ts` (pipes and rails) and `world/rails/place.ts` (rails only).
- **A count's unit is `null` on the wire**, not left out of the JSON: the response shape stays the same, and the field is nullable.
- **A Trains tab risk with no position** now reads "…, place not known (on no track the save still holds)" like the Rail design tab. Before, it showed the site title alone. The ticket asked for this.
- **Evidence:** the pipe tab's shot is the existing `kind-folds` (the pump's count shows there); the Rail design tab gets a new `rail-design-numbers` shot, since none of its existing shots showed numbers.

## Checks

`check.sh dotnet` on the affected tests ok; `check.sh web` ok; `check.sh e2e` ok (388 passed, 48 skipped); `evidence-alike` clean for `rail-design-numbers`, `rail-design-unused-hidden` and `rail-design-tab`.

After merging the integration branch (#350's train risk standing and #352): the recorded answers conflicted, so they were recorded again from the merged code. Against the integration branch's recording, the diff holds only the number names and units above. `check.sh dotnet` ok (2282 passed, 1 skipped), `check.sh web` ok, `check.sh e2e` ok (388 passed, 48 skipped), `evidence-alike` clean.
