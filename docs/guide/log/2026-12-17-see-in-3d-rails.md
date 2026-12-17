# See in 3D for rail design and train risks

Ticket #365 of spec #357. When a rail design risk is chosen on the map's Rail design tab, or a train risk with a place on its Trains tab, a **See in 3D** link appears under it. It opens the area 30 m around the risk's place, at every height, as an ordinary area link. The 3D view opens with the risk chosen in its tab and framed, and a reload or a shared link does the same.

## What was built, and how

- **See in 3D** (`web/src/app/world/area/see-in-3d.ts`, new, a pure model):
  - `linkTo(problem)` takes `{ snapshot, railDesignRisk }` or `{ snapshot, trainRisk, train }` and gives `{ route, query }`. The route is `/snapshots/<id>/area`, and the query holds `x0..y1` in centimetres plus what to choose: `railDesign=<kind>&at=<sitsAt>`, or `trainRisk=<kind>&at=<sitsAt>&train=<id>`. A risk with no place gets no link (`null`).
  - `choiceFrom(query)` reads that back as a `SeeIn3dChoice` (`{ tab: 'rail-design', kind, sitsAt }` or `{ tab: 'trains', kind, sitsAt, train }`). A plain area link gives `null`.
  - `areaAroundPlace(metres)` is the one function from a place in metres to the area, for #366. It calls the existing `areaAround` with a 3,000 cm margin and drops `z0`/`z1`. **An area with heights would be a factory's box** to the 3D page, which clips to it; the spec wants every height.
- **Rails in the scene** grew `choose(choice)`. It holds the choice until the reports are in, then:
  - for the Rail design tab, picks the risk with that kind and `sitsAt`, and first switches *unused rail networks too* on if the risk is on one
  - for the Trains tab, chooses the named train and picks the risk under it; if that train only appears as held up (no risks under it in the area), it uses the first train that lists the risk.
- **Framing waits for the page.** `RailsView` got `areaFramed`, and the page's `framed` flag became a signal. Without this, a risk chosen from the link before the page first framed the area got framed and then lost when the area was framed over it. A risk now frames only after the area has.
- **The area page** reads the query once (`inject(ActivatedRoute).snapshot.queryParams`), opens the choice's tab and hands the choice to Rails in the scene. Phones and tablets still fold the tab away (`closeWhereItCovers`), so they land on the lit-up risk in the view.
- **The map** computes the two links (`designRiskIn3d`, `trainRiskIn3d`) and passes them to `RailDesignTab` and `TrainsTab` through a new optional `seeIn3d` input. The tabs show the link under the picked risk. The 3D page passes nothing, so the tabs there have no link.

## TypeScript / Angular points worth noticing

- No .NET in this step.
- **Setting a `linkedSignal` right after its source keeps the value** (primer, *Frontend*): `showUnused.set(true); picked.set(risk)` holds, because `set` syncs with the source first.
- **`ActivatedRoute` in a page that is also embedded:** the factory page embeds the area page, so there the route is the factory's, which has no choice in its query, and `choiceFrom` gives `null`. Like reading `HttpServletRequest` parameters in a Spring component that is sometimes included in another view.
- `RouterLink` in a component test needs `provideRouter([])`. The tabs import it, but only the tests that give a link render one.

## Tests

- `see-in-3d.spec.ts`: a 30 m margin in centimetres with no heights; the area and the choice for a rail design risk and a train risk, round-tripped through a URL query (what a reload does); no link without a place; no choice from a plain area query, or from a train risk with no train.
- `rails-in-the-scene.spec.ts`:
  - *chooses the risk a See in 3D link names once the risks are in, and frames it*
  - *chooses a named risk on an unused network with its network's risks shown*
  - *frames a named risk only once the page has framed the area*
  - *chooses the train risk a See in 3D link names under the train it names*
  - *chooses a named train risk under one of its trains when the train it names is only held up*
- `rail-design-tab.spec.ts` and `trains-tab.spec.ts`: *offers a See in 3D link under the picked risk when the page gives one*.
- **Page test:** `e2e/rails-3d.spec.ts`, *See in 3D on the map opens the area…*: from the map's Rail design tab (the junction at 3,047, -1,576) to the 3D view, checking the URL, the yellow lit risk and the chosen risk's details, then the same again after a reload. Then from the Trains tab (*T1 Wrong 1*, signal at 2,810, -1,739) to the Trains tab in 3D with the train open and "22 m of the train sticks out". Screenshot `see-in-3d`.
- **No recorded call was added:** the 3D page for the rail world calls what it already called, so `api.json` is unchanged.
- **No test moved.**

## Design

- **See in 3D** hides the margin, the centimetres and the query's encoding. The map passes it a risk, the area page passes it the query, and neither knows the parameter names.
- **Rails in the scene** owns finding the named risk in its reports, the unused toggle and which train to open it under. The page only opens the tab the choice names.

## Shortcuts

- **The map builds the two links in the page** (`designRiskIn3d`, `trainRiskIn3d`) from `railsOnTheMap`'s picks. The deep version is for `railsOnTheMap` to answer them itself, as it answers the picks.
- **The link only shows under the picked risk in the list.** The map has no chosen-risk section at the top of its tabs (#362's shortcut, one risk-details component for both pages).
- **The choice is read once, when the page is built.** A link to the same area page with another choice would only change it after a reload. Nothing links that way today.

## Technical choices to overrule

- **Query names:** `railDesign`, `trainRisk`, `at` and `train`, readable in a shared link. #366 can add `pipeDesign` and `piece` beside them.
- **A train risk opens under the train it was chosen for on the map**, falling back to the first train that lists it in the area.
- **The area is rounded to whole centimetres.**
- **On phones and tablets the tab opens folded**, so the view shows the lit-up risk first. On desktop the tab opens beside the view.
- **Look:** a stroked *See in 3D* button under the picked risk.
