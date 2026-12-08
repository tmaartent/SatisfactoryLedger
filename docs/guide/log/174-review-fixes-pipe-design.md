# Step 174 · Review fixes on the Pipe design tab

The code review of spec #204 (*The Pipe design tab: design risks on the map*) on its integration branch `feat/pipe-design-tab`. Branch `fix/pipe-design-review`. The API's response shape doesn't change.

## What changed, and why

- **The domain says which missing fact left each kind out.** `DesignRisks` (World.Domain/Pipes) holds one table, `Needs`, from each kind that needs a fact to that `KnownPipeFacts` flag; `LeftOut` is the kinds whose fact the snapshot lacks, and `DesignRiskReport.Unchecked` is now a dictionary from kind to that missing fact, not a set of kinds. `DesignRiskTexts.NotCheckedBecause(KnownPipeFacts)` words the reason per fact, so the kind→fact mapping lives once: a new kind gets its reason from the fact it's put under, and a new fact without a reason throws. Before, `DesignRiskTexts` repeated the mapping by giving each kind its reason. New test: *A kind not checked says which fact the snapshot lacks* (`DesignRisksTests`).
- **`DesignRiskTexts.Of` returns a `DesignRiskText` record** (title, summary, pages) instead of a 4-tuple destructured by position; the reason left the tuple with the first fix.
- **BR-A24** now says that every design risk carries its piece's place, and that a kind not checked says why, from the one fact the snapshot lacks.
- **The popup HTML moved to `web/src/app/world/map/design-risk-list.ts`** as `designRiskPopup(risk, title, names)`, beside `numberText`, `placementTexts` and `machineSummary`. A piece's name is resolved in one place, the map page's `riskNames` computed signal (`DesignRiskNames`: `piece` and `building`), which the list's `pieceName`/`machineSummary` and the popup both use. `drawDesignRisks` reads `riskNames()` and passes the value on, instead of the bare `this.pieceClasses();` that was there only to make the effect depend on it.
- **Renamed:** `standing()` → `rankInTheList()` (the sort rank of a kind's group: with risks, then checked without, then not checked); `MachinesNamed` → `MostMachinesNamed` (how many building names the summary shows before "and N more"). In `GLOSSARY.md`, *Unconnected Network* → *Unconnected network*, as its neighbours (*Pipe network*, *Burn rate*) are in sentence case.
- **A design-risk popup keeps clear of the *Select an area* button.** The popup is bound with `autoPanPaddingTopLeft: [5, 64]`: Leaflet pans the map so the popup's top stays 64 px below the map's top (the button is a 40 px mini FAB 12 px from the top), so on the iPhone its close button is no longer under the button. The e2e test *sets two risks on one pipe side by side…* now taps the close button for real (it failed on the iPhone before the padding).

## Technical choices to overrule

- **64 px top padding on every device**, not only where the button shows (touch screens): on a desktop a popup near the top pans a little further than it needs to. Measuring the button at run time would fit exactly but ties the map page to the button's layout.
- **The e2e test pans the map back** after closing the first popup (`panBack`, a mouse drag of the distance the pump marker moved), because on the iPhone the map is only about 140 px tall above the sheet and the pan pushed the second marker under the world picker. The drag pauses 100 ms before letting go (`LeafletInertiaWindow`) so Leaflet's inertia doesn't fling the map: Leaflet only counts the last 50 ms of a drag for its speed. The alternatives: open the second popup with the keyboard (Enter on the focused marker), or give the test a taller map.
- **`DesignRiskReport.Unchecked`'s type changed** (set → dictionary). It is the domain's interface to the World module, which is its only caller.

## Design

- **Owner of the concept:** which facts a kind needs is the domain's (`DesignRisks`); how the reason reads is the World module's (`DesignRiskTexts`). `DesignRiskReport`'s interface widens from "which kinds" to "which kinds, and the fact each lacks"; `DesignRiskTexts` gains `NotCheckedBecause` and loses the reason from `Of`.
- **Deletion test:** deleting `DesignRiskText` brings back a positional tuple; deleting `Needs` scatters the mapping back over `LeftOut`'s branches and the texts. On the web, deleting `designRiskPopup` from the list module puts the popup back in the map page, away from the texts it formats; deleting `DesignRiskNames` brings back two name lookups.
