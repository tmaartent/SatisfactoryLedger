# Deepening what spec #357 touched

Ticket #368 of spec #357, the deepening ticket (CLAUDE.md, *Deep modules*). It starts from the *Shortcuts* of the spec's eight step logs, then reads the spec's diff against `origin/main` for the four modules (Rail shapes, Track looks, Rails in the scene, See in 3D) and for what the area page and the map page do beyond placing them. No behaviour changes.

## What was built, and how

- **Track looks owns a track's rail network look** (`web/src/app/world/rails/track-looks.ts`). `TrackLooks` gains `network(trackId) → { offLargest, text }`: whether the track is off the largest rail network (the map's dashed casing) and the line *Rail network n of m[, unused: no train stops on it]*. `RailLayer` dropped its `LargestRailNetwork` rule and network count; Rails in the scene dropped its count too, and its looks are now built over all of `/map`'s tracks (not only those in view), so *n of m* counts every network as before.
- **One rail analysis for both views** (new, `rails/rail-analysis.ts`). `railAnalysis(snapshot)` holds the `/rails` and `/rail-design-risks` resources, the blocks Track looks needs, the two failure reasons, and `signalsInError(showUnused)`; `trainChoice()` holds the chosen train and its picked risk, let go of when another train is chosen. `railsOnTheMap` and `railsInTheScene` both take them, and each only draws.
- **`railsOnTheMap` answers the See in 3D links of its picks**: `designRiskIn3d` and `trainRiskIn3d`, which the map page built itself. The page now only binds them into the tabs.
- **One component for a chosen rail risk's details** (new, `rails/rail-risk-details.ts`, `app-rail-risk-details`). The area page's risk card and its Rail design and Trains tabs' chosen-risk sections were three copies of the same template; each now places the component. Its styles moved from `area-page.scss` with it.
- Files: `web/src/app/world/rails/{track-looks,rail-layer,rail-analysis,rails-on-the-map,rail-risk-details}.ts`, `web/src/app/world/area/{rails-in-the-scene.ts,area-page.ts,area-page.html,area-page.scss}`, `web/src/app/world/map/map-page.{ts,html}`.

## Tests

- **New, at the deepened interfaces:** `track-looks.spec.ts` (*a track's rail network*, two tests); `rail-analysis.spec.ts` (`trainChoice`, two tests); `rails-on-the-map.spec.ts` (*See in 3D from a picked rail risk on the map*, two tests); `rail-risk-details.spec.ts` (two tests).
- **None moved or rewritten.** The spec's tests (`rails-in-the-scene.spec.ts`, `rails-on-the-map.spec.ts`, `map-page.spec.ts`, `e2e/rails-3d.spec.ts`, `e2e/rails.spec.ts`) pass as they were.

## Points worth noticing

- No .NET in this step. The Angular point: a component's styles are scoped to its own template (emulated encapsulation), so moving markup into a child component takes it out of reach of the parent's `.risk-card p` rules. The child styles itself by where it sits, with `:host-context(.risk-card)`; see the primer, *Frontend*. Java/Spring has no counterpart; it's as if each JSP fragment had its own stylesheet.

## Design

Each module against the interface the spec agreed:

- **Rail shapes** (`World.Results/RailShapes.cs`): `RailShapes.Of(RailLayoutDocument?)` as agreed; `WorldMap.For` and `RailResults.Compute` only copy from it; `RailLayout.IsUnused` is asked by the shapes and by `RailDesignRisks`. Unchanged here.
- **Track looks**: as agreed (`trackLooks(tracks, blocks)` → colour, path-block mark, legend), widened by `network(trackId)`. Deletion test: without it, the map's layer and the scene would again each count networks and word them.
- **Rails in the scene** (`area/rails-in-the-scene.ts`): `attach(stage)`, the two reports, the chosen risks and the unused toggle, `hitBy`/`pointAt` for a press, `choose(choice)` for *See in 3D*, as agreed. It answers more than the spec named, for the page to only place it: the legend's `key`, the `card`, the chosen risks' details, the two failure reasons, the rail piece `picked` for the Info panel with `letGo`, `bounds()` to frame an area with only rails, and `dispose()`. Its implementation now stands on `railAnalysis`, an internal seam shared with `railsOnTheMap`.
- **See in 3D** (`area/see-in-3d.ts`): `linkTo(problem)` and `choiceFrom(query)` as agreed. Unchanged.
- **`railAnalysis`** (new): deletion test: without it, the two resources, the blocks, the BR-A26 rule for signals in error and the train-choice reset reappear in both views.
- **`RailRiskDetails`** (new): deletion test: without it, three copies of the details template in the area page, and a fourth when the map's tabs show them.

## Shortcuts

Per shortcut of the spec's step logs: **done**, or **carded** for the next architecture review.

- *rail design tab 3D*: no page assertion that a factory's view has no Rail design tab. **Carded**: no test world has both a factory and rails.
- *rail design tab 3D*: the chosen risk's details live in the page template. **Done** in part: one `app-rail-risk-details` for the page's three copies. Showing them on the map's tabs would change what the map shows: **carded**.
- *rail pieces info*: the signal and platform names written again beside `rail-layer.ts`'s tooltips. **Done** for the rail network line (Track looks); the signal and station wording is **carded**, since it means rewriting the map's HTML tooltips.
- *rail pieces info*: no highlight on the picked rail piece. **Carded**: new behaviour.
- *rails in 3D area*: the two rail resources and `signalsInError` written again. **Done**: `railAnalysis`.
- *rails in 3D area*: tracks sampled with `sampleCurve3d` after converting to centimetres. **Carded**: one conversion per track, no second sampler; worth it only with a metres sampler elsewhere.
- *rails in 3D area*: the height cut-off clips rails only through the roof plane. **Carded**: changing it changes what the view shows.
- *risk card 3D*: no card on a phone. **Left for the review** (owner's question).
- *risk card 3D*: the card and the tab's section are two templates. **Done**: `app-rail-risk-details`.
- *risk card 3D*: the 6th train colour close to a station's orange. **Left for the review** (owner's question).
- *see in 3D pipes*: the area page's pipe design state stays in the page. **Carded**: a *pipe risks in the scene* module, outside this spec's four modules.
- *see in 3D pipes*: the selected conveyor from a link is handled in the page. **Carded**: the page has no selection module; it goes with the previous card.
- *see in 3D pipes*: the popup built in `MapPage`. **Carded**: the conveyor drawing has no module of its own, outside this spec.
- *see in 3D pipes*: a thin belt is hard to click on the map. **Left for the review** (owner's question).
- *see in 3D rails*: the map builds the two links in the page. **Done**: `railsOnTheMap.designRiskIn3d`, `trainRiskIn3d`.
- *see in 3D rails*: the link only under the picked risk in the list. **Carded**: with the map's tabs showing `app-rail-risk-details`, a behaviour change.
- *see in 3D rails*: the choice is read once, when the page is built. **Carded**: nothing links to the same area page with another choice today.
- *tracks before analysis*: `RailShapesToMap` re-copies the Contracts records. **Carded**: one set of response records across `World.Results` and `World` means moving `/map`'s `internal` records; a .NET change of its own.
- *tracks before analysis*: the stored rails result still holds curves. **Carded**: needs the result version bump the spec ruled out.
- *tracks before analysis*: `RailLayer` dashes the casing off the largest network itself. **Done**: `TrackLooks.network(id).offLargest`.
- *trains tab 3D*: choosing the same train risk again doesn't let go. **Done** already, by a later ticket: `trains-tab.html` toggles (`picked.set(picked() === risk ? null : risk)`).
- *trains tab 3D*: the chosen risk's details in the page template. **Done** with the Rail design one: `app-rail-risk-details`.
- *trains tab 3D*: the pick-and-reset rule written twice. **Done**: `trainChoice()`.
- *trains tab 3D*: no page assertion that a factory's view has no Trains tab. **Carded**, as the Rail design one.

New, from this step: none.

## Technical choices to overrule

- **`network(trackId)` as a second method on `TrackLooks`**, not two more fields on `TrackLook`: the spec's tests compare a whole `TrackLook` with `toEqual`, and they were to pass unchanged.
- **`trainChoice()` lives in `rail-analysis.ts`**, beside the resources, rather than beside `railDesignChoice` in `rail-design-listing.ts`, which is about the design risks only.
- **`RailRiskDetails` is an inline-template component** with `display: contents` and `:host-context(.panel)`/`:host-context(.risk-card)` for the margins and fonts it had in each place. It lists the trains only when there are any; the Trains tab's section used to render an empty list when none of the risk's trains was found, which showed nothing either.
