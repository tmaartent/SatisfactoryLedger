# The Pipe design tab is the shared risk tab (#522, spec #516)

**Kind:** feature

The last part of card 9 of the architecture review of 2026-12-27; #521 gave the kinds their order.

## What was built

- **The Pipe design tab** lists its kinds under the headings *Stops the flow*, *Can stop a machine later*, *Works badly* and *Needless*, also a kind without risks or not checked. Its source is now a link to the Pipeline Manual, as the other tabs' sources are.
- **A picked pipe risk's card** says its order and its summary, on the map and in an area's view.
- **`design-risks/pipe-design.ts`** says what is the pipes' own: the order's titles, the piece's name with how a secondary output comes in (*comes last*), the machines a risk concerns, the word *unconnected* and the toggle's text. It is a function of the building names, where `railDesign` and `pathDesign` are constants, since a pipe risk is named by its piece's building.
- **The shared tab** (`risks/design-risks-tab.*`) learned four things:
  - the family's own word for *unused* (`unusedWord`);
  - *not checked* for one kind, while the others were checked;
  - `placeLink`, with which a page makes each risk a link instead of a button;
  - opening the kind of a risk picked from outside, such as by *See in 3D*.
- **Gone:** `pipe-design-tab.*`, and the listing, grouping and kind shape in `design-risk-list.ts`. The choice (`pipe-risk-choice.ts`) gives `family` and `failed` in place of `answer`, `listing` and `buildingName`.

## Points worth noticing

No .NET in this step. In Angular:

- **A bound property is only written when its value changes.** `[open]="holdsThePickedRisk"` on a `<details>` closes it again once the pick is let go of. The tab remembers the kinds picked from in a `linkedSignal`, a set that only grows (primer, *Frontend*).

## Design

- **The shared tab got deeper.** Its interface grew by one input and one field of the family, and a family now answers a kind's colour (`colourOf`) instead of handing over its table; the pipes' tab, listing and styles are gone.
- **`DesignRiskFamily` is what a family of design risks has to say,** much as a Java interface with one implementation per family. All three (pipes, rails, vehicle paths) are now behind it.

## Shortcuts

- **`design-risk-list.ts` no longer holds a list,** only the pipe markers' looks and the popup's text. The deep version: it folds into `pipe-design.ts`, so one module says how a pipe risk is told. Not now, because `pipe-risks-on-the-map.ts` imports it and #525 edits that file at the same time.
- **The choice still copies `piece` into `sitsAt`,** the name the shared family uses for where a risk sits. The deep version: `/design-risks` calls it `sitsAt`, as the rail and vehicle path answers do. That is a contract change, outside this ticket.

## Technical choices to overrule

- **All three design tabs open the kind of a picked risk** (*See in 3D* leads to an open kind). Only the pipes' did. A kind stays open after *Clear*, where the pipes' used to fold shut.
- **Picking a risk of an unticked kind ticks that kind again,** as on the other tabs, so its markers come back.
- **In an area's view, a second click on a picked pipe risk lets go of it,** as on the other tabs. On the map it stays picked, since the second click brings the map back to its place.
- **The machines stand on a line of their own** below the numbers, where the rails' trains stand; they stood beside the piece's name.
- **How a secondary output comes in stands behind its piece's name** (*Clean Pipeline Mk.2: comes last*), as a dead end's direction does, so the card says it too.
- **The texts name the pipes:** "No pipe design risks stand here." and "The pipe design risks couldn't be worked out", in the pattern of the other tabs.
- **A kind with a reason reads *not checked* only when it lists no risk;** with risks it shows their count and the reason below. Of the design risk kinds, only the pipes' have a reason of their own.
