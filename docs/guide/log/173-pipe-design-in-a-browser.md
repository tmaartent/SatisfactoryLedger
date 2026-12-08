# Step 173 · The Pipe design tab in a real browser

Ticket #209 of the spec *The Pipe design tab: design risks on the map* (#204). Branch `feat/209-pipe-design-in-a-browser`, on the integration branch `feat/pipe-design-tab`, after step 172. Test-only.

## What changed

- **The recorded answers have a second snapshot, the pipe test world** (`PipeTestWorld.sav`), beside Development: its map, analysis and design risks (42 risks, every kind). `e2e/record.mjs` takes the pipe test world's snapshot id as a second argument, visits its map, and keeps both snapshots in the snapshot list and the nodes both use. `e2e/fixtures/api.json` gains `pipes`, its id; `pages.pipes` in `e2e/test.ts` opens its map.
- **Recorded anew against the AppHost**, with the catalog, the node table and both saves imported into the worktree's database. Development's answers are unchanged but for new ids, dates and its analysis, which the current analysis version writes a little differently.
- **`e2e/pipe-design.spec.ts`**: one page test per feature of the tab, each taking its screenshot (`evidence`) at the moment that shows it: `pipe-design-tab`, `kind-folds`, `kinds-greyed`, `risk-focus`, `unconnected-switch`, `risk-markers`, `two-risks-one-pipe`, `risk-popup`, `kind-unticked`, `nodes-under-their-tab`, `pipe-design-phone` (phones only).
- The snapshot picker's test in `layout.spec.ts` now expects both test worlds.

## Why

Until now the tab and its markers were only tested in jsdom, where nothing is laid out: whether two markers on one pipe stay apart and clickable, whether a popup fits on a phone, and whether the tab reads on a phone without sideways scroll needs a real browser.

## Technical choices to overrule

- **No pipe in the pipe test world carries two risks.** The closest are *a pump without power* (`Build_PipelinePump_C_2147177183`) and *a feed pipe below the input* on the pipe it sits in (`Build_PipelineMK2_C_2147177182`), 1 m apart on one pipe line and one network. The test focuses the map on the pump, takes the nearest feed-pipe marker, and checks the two are at least a dot apart and that each opens its own popup. Without the offsets the two dots would lie on top of each other at every zoom, so this tests the same thing. The alternatives: hand-edit the recording so one risk moves onto the other's pipe (a recording that no longer matches the save), or the owner builds a pipe with two risks in the test world.
- **A second snapshot in the recording**, not a switch of the whole recording to the pipe test world: most page tests are written against Development (its factory, its 3D area, its h1).
- **The not-checked kind is made in the test**, not in the recording: a fresh import checks every kind, so *greys out the kinds…* answers Development's design risks itself with *Buffers in a row* not checked and the endpoint's reason for gases. The recording stays what the API answers.
- **The pipe test world's map answer is about 0.5 MB** of the recording (746 logistics pieces). Kept whole rather than trimmed, so `record.mjs` stays a plain recorder.
- **The marker tests collapse the sidebar on a tablet**, where the tab lies over the map; on a phone the tab is a sheet under the map and stays open. The markers follow the open tab, not whether the pane is shown.
- **The first popup is closed through its close button's click event**, not a tap: on the iPhone the *Select an area* button lies over the popup's close button when the popup opens near the top of the map. Found by this test, left for the owner to judge; a tap on the map closes the popup too.
- **The nodes test answers the icon list** with iron ore only, so the node is a DOM pin a locator can count (see the primer, *Canvas or DOM depends on the recorded answers*).
- **The recording was made in the worktree's own database** (Aspire names the volume after the AppHost's path): the catalog, the node table, Development and the pipe test world were imported there. Nothing was deleted; the temporary *Iron Plates* factory `record.mjs` makes is deleted by it, as before.

## Design

No `src/` change: the module that owns the concept (the map page) and its interface stay as step 172 left them. The new spec file is the tab's page tests; deleting it would leave the layout and the clicks on a real screen untested.
