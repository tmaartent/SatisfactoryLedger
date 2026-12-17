# Rail design tab in the 3D view of an area

Ticket #362 of spec #357. An area's 3D view, never a factory's, gets a Rail design tab listing the rail design risks whose place lies in the area. Choosing one lights it in yellow with a ring and frames it; its details show at the top of the tab; choosing it again, or *Clear*, lets go.

## What was built, and how

- **Rails in the scene** (`web/src/app/world/area/rails-in-the-scene.ts`) grew the area's rail design report and the chosen risk:
  - `designReport`: `/rail-design-risks` with only the risks whose `position` lies in the area (a risk with no place is left out), and the whole report's kinds, so the existing `RailDesignTab` takes it unchanged in shape.
  - `designRisksFailed`, `showUnusedDesignRisks`, `pickedDesignRisk`, and `chosenDesignRisk` (order, title, summary, place) for the top of the tab, which #364's card can take too.
  - The view it's given (`RailsView`) gained `openTab` and `frame(box)`: the risk is lit only while the Rail design tab is open, as on the map, and framed once per choice.
  - Inside, `RailDrawing.highlight` draws the risk's tracks as a wider yellow ribbon, a yellow ball at each of its signals' markers and a yellow ring at its place, unlit and drawn through what stands in front (`depthTest: false`), and returns their box.
  - Signals in error still come from the whole report, now with the tab's unused toggle (BR-A26): ticking *unused* turns an unused network's signals in error red, as on the map.
- **The listing module** (`web/src/app/world/rails/rail-design-listing.ts`) grew `railDesignChoice(report)` (the unused toggle and the pick that hiding unused risks again lets go of), `railDesignDetails` and `railDesignPlace`. `railsOnTheMap` now takes its pick and toggle from `railDesignChoice` instead of its own copy of the `linkedSignal`.
- **The area page** places the tab (`area-page.html`, gated on `factory() === undefined`) and projects the chosen risk's details and *Clear* into the tab's `<ng-content>`; it passes `openTab` and `frame` (`FocusedPartMinimumAcrossMetres`). A press on a building, belt or rail piece no longer switches away from the Rail design tab, as for the Pipe design tab.
- **`RailDesignTab`**: one line changed, a second click on the picked risk lets go (see *Technical choices*). Its site titles moved into the listing module as `railDesignPlace`.

## TypeScript points worth noticing

- No .NET in this step.
- An Angular `model()` set to the value it already holds emits nothing (primer, *Frontend*), so "choose again lets go" can't be done by the page through `[(picked)]`: the toggle sits in the tab's click handler.
- `railDesignChoice` is a function that makes signals, called in an injection context, like a Spring `@Bean` factory method; both the map's and the 3D page's module call it.

## Tests

- `rails-in-the-scene.spec.ts`, *the rail design risks of an area*: which risks lie in the area (and kinds kept); hiding unused risks again lets go of a chosen one; the chosen risk's tracks, signal and ring lit yellow while the tab is open, nothing while another is; framed once around its place; the details and nothing once let go.
- `rail-design-tab.spec.ts`: *lets go of a risk picked again*.
- `rails-on-the-map.spec.ts` unchanged and green over the shared `railDesignChoice`.
- **Page test:** the journey in `e2e/rails-3d.spec.ts` carries on: the Rail design tab lists 1 risk and offers 6 more on unused networks; choosing *Block at 3,047, -1,576* shows *Can lock or collide*, the title and place at the top and lights yellow pixels (where the tab doesn't cover the view); screenshot `rail-design-risk-in-3d`; choosing again and *Clear* let go; ticking the toggle lists 7. The factory view's lack of the tab is by the template's gate; the rail world has no factory to open a factory view on.
- No recorded call was added: the page already loaded `/rail-design-risks`, so `api.json` is unchanged.
- No test moved: the ticket grows Rails in the scene and the listing module; the map's pick tests stay where they were and now cover the shared choice.

## Design

- **Rails in the scene** owns the area's rail design report, the chosen risk and its highlight; the page only places the tab and wires `openTab` and `frame`. What it hides: the area filter, the BR-A26 toggle rule, the highlight geometry and drawing through, and framing once per choice.
- **The listing module** now owns the pick-and-toggle rule once for both views, where #357's map had it inline.

## Shortcuts

- **No page assertion that a factory's view has no Rail design tab**: the rail world has no factory, and the Development world has no rails; the gate is one `@if` in the template.
- **The chosen risk's details live in the page template** (projected into the tab), not in the tab, so the map's tab doesn't show them yet. The deep version is the tab showing its own picked risk's details on both pages.

## Technical choices to overrule

- **`RailDesignTab` changed by one line** despite "reused unchanged": a second click on the picked risk now lets go, on the map too, since a `model()` can't tell the page about a repeated click. The alternative was a DOM click listener on the tab's host in the page.
- **The chosen risk is lit only while the Rail design tab is open**, as on the map.
- **Lit signals are a yellow ball at the signal's marker**, not a recoloured marker; tracks a 4.5 m wide yellow ribbon; the ring 12 m across; all opaque and drawn through what's in front.
- **A risk with no place is left out** of the 3D list, and the area filter is by the risk's place only, not by its tracks.
- **The tab sits between Pipe design and Factories** in the sidebar (order 0.6).
