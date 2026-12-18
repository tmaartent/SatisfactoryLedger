# One rail risk choice

Card 3 of the [2026-12-18 architecture review](../../architecture/reviews/2026-12-18.md). The map and the 3D view of an area each held the same four writable signals: show unused, picked design risk, chosen train and picked train risk. Each also worked out which risk is lit for the open tab, and turned a train risk into the tracks and signals to light. Both now hold one module, *the rail risk choice*, as `choice`. The owner confirmed the seam before the work: the four signals, `lit`, the two *See in 3D* links and `choose`. Nothing visible changes.

## What was built, and how

- **`railRiskChoice(view)`** (new, `web/src/app/world/rails/rail-risk-choice.ts`):
  - It takes four things from its view: the snapshot, the design risks the tab lists, the trains the tab lists, and the open tab.
  - It answers the four writable signals with their let-go rules. A picked train risk is let go when another train is chosen. A picked design risk is let go when hiding the unused networks drops it; this is `railDesignChoice`, now behind it.
  - It answers `lit`: the tab, the risk, and its `place` (tracks, signals, position, standing train).
  - It answers `designRiskIn3d` and `trainRiskIn3d`, the *See in 3D* links.
  - `choose(link)` waits for the risks to load, then picks the risk a link names, under the train it names or one that holds it.
  - It replaces `trainChoice` (gone from `rail-analysis.ts`, along with its spec) and Rails in the scene's `choose`. It also exports the tab keys `RailDesignTabKey` and `TrainsTabKey`, which both views used to declare.
- **Rails on the map** (`rails-on-the-map.ts`) lost six members and `shownOfTrainRisk`. Its `RailLayer.highlight` now takes `lit.place`, and the layer's own `PickedRisk` type is gone.
- **Rails in the scene** (`area/rails-in-the-scene.ts`):
  - Its interface went from 13 signals and 7 methods to 10 members and 6 methods, one of the members being `choice`.
  - It keeps what only the scene does. It filters the design risks and trains to the area before handing them to the choice. It works out the routes of a lit train risk (`routesOf`), and the card and the risk's details.
- **The pages and templates** reach the choice through `rails.choice` (`map/map-page.html`, `area/area-page.{ts,html}`).

## Tests

- **New, at the module's interface:** `rail-risk-choice.spec.ts`, 12 tests, on plain signals with no `Api`. They cover:
  - what is lit by tab, and a train risk's signal and standing train;
  - both let-go rules;
  - both links;
  - choosing from a link: waiting for the risks, showing the unused networks, and a train that is only held up.
- **Changed only in how they reach the choice:** `rails-on-the-map.spec.ts` (20) and `rails-in-the-scene.spec.ts` (55). No assertion changed.
- **Removed:** `rail-analysis.spec.ts`. Its two `trainChoice` tests are the let-go test of the new spec.
- **Unchanged:** e2e (420 passed, no screenshot changed).

## Points worth noticing

- No .NET in this step. The TypeScript point: `LitRailRisk` is a union on `tab`, so `lit.tab === 'trains'` narrows `lit.risk` to a `TrainRiskResponse` with no cast. Java 21's sealed interfaces with record patterns do the same in a `switch`.

## Design

- **Owner of the concept:** *the rail risk choice* owns what is chosen on the rail tabs, what that lights, and the links to it. It's a new module with two adapters, the map's and the scene's, so its seam is a real one.
- **Deletion test:** delete it and the four signals, the lit rule, the train risk's lit signal and the links go back into both views as two copies. `choose` goes back into the scene alone.
- **Interface:** as agreed, plus `tab` and `risk` on `lit`. The scene needs those to frame a risk once and to word its card.

## Shortcuts

- **The scene still works out a lit train risk's routes** (`routesOf` in `rails-in-the-scene.ts`), so its drawing doesn't only draw. The map draws the chosen train's route from `chosenTrain` instead. The deep version gives the choice a lit risk's trains and leaves the colours and the tracks in view to each adapter. It was left out because the two views show routes differently today, and the card didn't ask for it. Carded for the next review.
- **The worded risk details** (`chosenDesignRisk`, `chosenTrainRisk`) and the card's switch on the tab stay in the scene. The map's tabs word the same risks inside their own components. The deep version answers the details from the choice, where both views would read them. Left out because it's a different concept, the wording, and close to card 4 (one description of a rail piece).
- **Templates reach through `rails.choice.pickedTrainRisk`.** The tabs could take the choice whole instead of four two-way bindings. That would change the tabs' interfaces, which this card didn't touch.

## Technical choices to overrule

- **The module is named the *rail risk choice*** (`railRiskChoice`) rather than the card's *rail choice*. This keeps it apart from `RailChoice` in `see-in-3d.ts`, which is what a link names.
- **Rails on the map has `choose` too**, though the map never receives a link. It comes with the shared module.
- **A rail design risk's place has `standing: null`**, where the old code left `standing` out. Both drawings test it as true or false, so nothing changes.
- **The tab keys are exported constants**, not a type over the tab keys. The page's `riskTabOpen` still uses plain strings (a shortcut already named in the area-in-the-scene log).
