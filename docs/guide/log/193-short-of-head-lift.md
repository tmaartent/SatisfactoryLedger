# Step 193 · Short of head lift, listed as a design risk

Ticket #250 of spec #248 (card 5 of the architecture review of 2026-12-09). Branch `feat/250-short-of-head-lift`, from the integration branch `feat/head-lift-status`, after #249 (the head lift status) and #243 (the per-kind table).

## What was built

- **A new kind, `ShortOfHeadLift`** (`World.Domain/Pipes/DesignRiskKind.cs`), placed beside `NearTheLimit` in the kinds' order, so the API's `kinds` list and the tab show it after *Near the limit*.
- **Its row in the per-kind table** (`DesignRiskKinds.Of`): title "Short of head lift", summary "Fluid can't get over this pipe: its top is above where the fluid's push runs out.", pages "p. 5", and near the limit's needed fact (`KnownPipeFacts.PumpDirection`), so a snapshot without it gives the same "not checked" reason.
- **The check** (`DesignRisks.RisksOf`): one design risk per pipe segment, not on a gas line, whose head lift status is short of head lift, with one number, "how far short", in metres. `NetworkView.HowFarShortOfHeadLift` reads the status from `HeadLift.Statuses`, as `HeightLeftNearTheLimit` does: nothing compares reaches and tops here.
- **`api/openapi.json`**: `DesignRiskKind` gains `shortOfHeadLift`. The web client is generated again.
- **Web** (`design-risks/design-risk-list.ts`): `pipeDesignLooks.shortOfHeadLift` is dark red `#b71c1c`, among the failing kinds, with its own marker offset. The `Record<DesignRiskKind, …>` didn't compile until it had one. Nothing else in the web changed: the tab, the markers, the 3D highlights, unticking and focusing already work per kind.
- **The recorded answers** (`web/e2e/fixtures/api.json`): the Pipe Test World's design risks list the 10 pipes short of head lift and the kind with count 10. The Development snapshot's list the kind with count 0. Edited, not recorded again: see *Technical choices*.

## Tests

- **Hand-made layouts** (`World.Domain.Tests/Pipes/ShortOfHeadLiftTests.cs`): a riser 15 m above the extractor is reported once, as 4 m short (the max reach is 11 m); a riser 10.5 m up is near the limit and not short; the same riser on a gas line isn't reported; without the pump direction fact the kind isn't checked, for the same reason as near the limit. `DesignRiskKindsTests` lists the kind among those that need the pump direction.
- **The Pipe Test World** (`World.Tests/DesignRisksTests.cs`): "10 max" is short of head lift and "10 wrong" isn't (it stays near the limit, as the existing test asserts); the pipes the design risks call short are exactly the ones the map draws short; the kind's title, summary and page. Every other kind's tests are unchanged and green.
- **The API** (`WorldDesignRiskApiTests`): every kind but the pump on a gas line hits on the Pipe Test World, now 15 kinds.
- **Journeys:**
  - the map (`e2e/pipe-design.spec.ts`): *Short of head lift · 10* in dark red, 10 markers in its colour; folded open it cites p. 5 and its part says "how far short: 4 m"; unticked, its markers go (64 left) and, focused through its part's link, the pipe is still orange on the map. The other counts in the file grew by the 10 new markers and the one more quiet kind.
  - the 3D view (`e2e/pipe-design-3d.spec.ts`): with the feed pipe's risk made short of head lift and its map answer short, the kind is listed in dark red and lights the pipe; clicking its part frames it; unticked, the highlight goes and the orange tube shows (more orange pixels than under the highlight).
- **Evidence:** `short-of-head-lift`, the tab with the new kind folded open.

## Design

- **Owner of the concept:** the design risks module, `DesignRisks` in `World.Domain/Pipes`, with its kinds table `DesignRiskKinds`. Its interface grows by one enum value and one table row; `DesignRisks.Find` keeps its signature.
- **The status stays the head lift module's** (`HeadLift.Statuses`, step 191). `HowFarShortOfHeadLift` is a private view method that reads it, a twin of `HeightLeftNearTheLimit`.
- **Deletion test:** delete `HowFarShortOfHeadLift` and its three-line rule in `RisksOf` would inline the same pattern match; it stays for symmetry with near the limit, at no cost in depth. The kind itself earns its place: without it a pipe that will fail is only an orange tube, not in the list of design risks.

## .NET points

- **An enum value in the middle** (`ShortOfHeadLift` after `NearTheLimit`) renumbers the values after it. Nothing stores the numbers (the API writes the names, camelCase, and design risks aren't stored), so the order is free to follow the list. Java's `ordinal()` has the same trap; a stored C# enum would need explicit values.
- **The compiler as a checklist:** in TypeScript, `Record<DesignRiskKind, PipeDesignLook>` failed to compile until the new kind had a look. In C#, `DesignRiskKinds.Of` is a switch expression with a throwing default arm; the guard is `DesignRiskKindsTests`, a theory over `Enum.GetValues<DesignRiskKind>()`.
- **Testing a shaded colour in 3D:** see the primer's new row *A shaded colour has no one pixel value*.

## Technical choices to overrule

- **The colour:** dark red `#b71c1c`, darker than *A pump without power*'s `#e53935`, and no orange, so it never reads as the orange tube or as *Near the limit*'s `#fb8c00`. Marker offset `[15, 20]`, the next free slot.
- **The number's name:** "how far short", in metres, unrounded in the domain as near the limit's "height left".
- **The recorded answers were edited, not recorded again.** The back end computed the Pipe Test World's whole design risks answer from the test save (`SnapshotDesignRisks.For`, with Nitrogen Gas known as a gas as the recording's catalog does, in a throwaway test). Without the new kind it equals the recording entry for entry, so its `risks` and `kinds` replaced the recording's. One side effect: *A pump that lifts nothing* moved from the end of `risks` to where the back end lists it.
- **One pipe short of head lift lies in the network nearest the "10 right" sign** (`Build_PipelineMK2_C_2147135140`, 4 m short), and others near "18 wrong"/"20 wrong" and "OF 13"/"VOP". The map already drew them orange (step 191). The test asserts "10 max" and "10 wrong" only, as the ticket does, and pins that the design risks and the map agree on which pipes are short. Whether "10 right" is truly short is a question for the owner and the game.
- **The 3D journey makes its own short pipe:** the Development snapshot has none, so the test turns the feed pipe's risk into *Short of head lift* and its map answer's status into short, in the test's own routes.
