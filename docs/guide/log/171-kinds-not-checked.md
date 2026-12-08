# Step 171 · The Pipe design tab: kinds with no risks, and kinds not checked

Ticket #207 of the spec *The Pipe design tab: design risks on the map* (#204). Branch `feat/207-208-kinds-and-markers`, on the integration branch `feat/pipe-design-tab`.

## What was built

- **The endpoint says why a kind wasn't checked.** `DesignRiskKindResponse` gains `notCheckedBecause`: for a kind the snapshot lacks the facts for, the reason as text; `null` for a checked kind. Three reasons, one per missing fact: which way pumps push; which pumps have power and which way valves point; which fluids are gases. Each ends "import the save again to check this", since a fresh import always reads those facts (only older stored snapshots lack them).
- **The tab lists every kind.** After the kinds with listed risks come the kinds checked with none, greyed out, "· 0"; then the kinds not checked, greyed out, "· not checked", with the reason under the manual's summary. Never "0" for a kind not checked.
- BR-A24 says the reason is given.

## How

- **Backend:** `DesignRiskTexts.Of(kind)` returns a fourth element, `NotChecked`, beside the title, summary and pages: all a kind's wording in one switch. `SnapshotDesignRisks.For` passes it on only when the kind is unchecked. `api/openapi.json` gains the property (required, `null | string`).
- **Web:** `designRiskGroups` (`design-risk-list.ts`) no longer drops empty kinds; it sorts the groups by standing, with risks, then checked without, then not checked, keeping the endpoint's order within each. The template marks a group without risks `.quiet` (grey text, normal weight title) and shows `notCheckedBecause` when there is one.
- **The e2e recording** gains `"notCheckedBecause": null` on each of its twelve kinds, so its answer still meets the contract.
- **Tests:** `WorldDesignRiskApiTests.A_kind_the_snapshot_lacks_the_facts_for_says_why_it_is_not_checked` stores a copy of the pipe test world without its gases (`SnapshotDocument.FromJson(...) with { Gases = null }`) and reads the reason for *a fluid buffer on a gas line*. In `map-page.spec.ts`: the order of checked-empty and not-checked kinds below the others, and the reason with no 0.
- **Files:** `src/Modules/World/SatisfactoryLedger.World/DesignRisks/{DesignRiskKindResponse,DesignRiskTexts,SnapshotDesignRisks}.cs`, `api/openapi.json`, `tests/SatisfactoryLedger.Api.IntegrationTests/World/WorldDesignRiskApiTests.cs`, `web/src/app/world/map/{design-risk-list.ts,map-page.html,map-page.scss,map-page.spec.ts}`, `web/e2e/fixtures/api.json`, `docs/domain/business-rules.md`.

## Technical choices to overrule

- **The reason's wording**: "The snapshot doesn't say which way its pumps push: import the save again to check this." (and the same shape for power and valves, and for gases).
- **The reason is keyed by kind in `DesignRiskTexts`,** as the ticket asked ("beside the kind's title and summary"). That repeats, in wording, which facts each kind needs, which the domain's `DesignRisks.LeftOut` already knows; the alternative, the domain reporting the missing `KnownPipeFacts` per kind, widens the domain's interface for three sentences.
- **The property is `notCheckedBecause`, a nullable string,** next to the existing `checked`, rather than replacing `checked`: a client that only wants yes/no keeps reading `checked`.
- **"Greyed out"** is the theme's muted text colour (`--mat-sys-on-surface-variant`) and a normal-weight title, not an opacity: opacity would lower the contrast that the axe sweep checks.
- **Empty and not-checked kinds still fold open**, to read what the kind is about.
- **A kind whose risks are all on unconnected networks** counts as empty while the switch hides them ("· 0"), since the counts follow what's listed.

## Design

- **The module that owns the concept:** the World module's design risks (`SatisfactoryLedger.World/DesignRisks`) for the wording; the map page's `design-risk-list.ts` for the listing order.
- **The interface changes** as the ticket agreed: `DesignRiskKindResponse.notCheckedBecause`.
- **Deletion test:** nothing new to delete; `standing` is the listing order in one named place, inlined into the `sort` it would hide the rule.

## .NET points

| .NET / C# | Java / Spring | TypeScript |
|---|---|---|
| **A tuple grows an element:** `(string Title, string Summary, string Pages, string? NotChecked) Of(kind)`, deconstructed with `(string title, …, string? notChecked) = …`. A named value tuple is a struct; the names are compile-time only. | No tuples; a `record TextsOf(...)` would be the twin. | `[title, summary, pages, notChecked] = of(kind)`, or an object. |
| **`with` on a record to edit a stored document in a test:** `SnapshotDocument.FromJson(source.Content) with { Gases = null }` makes an older snapshot without touching the JSON by hand. | Lombok's `toBuilder().gases(null).build()`. | `{ ...document, gases: null }`. |
| **A `string?` property is required and nullable in the contract** (see the primer, *Nullable, yet required*). | Springdoc leaves nullable fields out of `required`. | The generated type is `string \| null`, never optional. |
