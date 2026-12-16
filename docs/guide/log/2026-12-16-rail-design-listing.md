# 2026-12-16 · The Rail design tab's own listing

Slice 8 of the spec *Deepening the rail modules* (#343), ticket #352; card 7 (#339). Branch `feat/352-rail-design-listing`, on the integration branch `feat/343-deepening-rail-modules`. **A visible change:** while the risks on unused rail networks are hidden, their signals in error are no longer drawn red on the map.

## What was built

- **`railDesignListing(report, showUnused)`** (`web/src/app/world/rails/rail-design-listing.ts`) returns the listed risks, the count of risks on unused rail networks, and the order groups (each order's kinds, each with its listed risks). It came out of `RailDesignTab`, with the order titles. The pipe listing rule (`designRiskListing` in `design-risk-list.ts`) is untouched: pipes take nothing back.
- **`railsOnTheMap`** gains `showUnusedDesignRisks`, beside `pickedDesignRisk`. The signals in error it draws come from the listed risks only, and turning show-unused off lets go of a pick it hides.
- **`RailDesignTab`** takes `showUnused` as a `model` and lists through `railDesignListing`; the map page binds `[(showUnused)]="rails.showUnusedDesignRisks"`. Its own `showUnused` signal, `hidden`, `shown`, `orders` and `toggleUnused` went.
- **BR-A26** says a risk that isn't listed has no signal drawn red, and hiding it lets go of it if picked.

## How

- Test first at the three agreed seams. `rail-design-listing.spec.ts`: used networks only with the unused counted, all of them when asked for, the order groups in the report's order. `rails-on-the-map.spec.ts`: no signal drawn in error while the only risk is on an unused network and hidden, then drawn once shown; a picked unused risk let go of when hiding again; a picked risk on a used network kept.
- **Moved, not layered:** the tab spec's *lets go of a picked risk it hides again* went; `railsOnTheMap` does that now and its spec tests it.
- **Page test:** the Rail design journey in `web/e2e/rail-design.spec.ts` goes on after unchecking the toggle: the picked unused risk is let go of with the tab still open, no signal is drawn in error (in the Rail Test World every signal in error belongs to a risk on an unused network), and a new screenshot, `rail-design-unused-hidden`, shows the path signal back in its own colour. The old step that opened the Info tab to see the highlight go is gone: the pick is now let go of, so there's no highlight left to take off.

## Design

- **The module that owns the concept:** the listing is the Rail design tab's rule, in `world/rails`; show-unused belongs to the rails on the map, since the map draws from it too. `railsOnTheMap`'s interface widens by one member, as the ticket agreed.
- **Deletion test:** delete `railDesignListing` and the tab and the map each filter the risks again, two copies of one rule. It earns its place.
- The tab still works the listing out itself from `report` and `showUnused` (one call of the pure rule), and so does `railsOnTheMap`; the rule is written once.

## Web points

| Angular / TypeScript | Java / Spring |
|---|---|
| **`model()` on a child, bound with `[(showUnused)]` to a `WritableSignal` the parent owns:** the checkbox writes through to `railsOnTheMap`, and the state outlives the tab component. | A form-backing bean held in the session rather than the request: the view writes to it, someone else owns it. |
| **`linkedSignal` reruns on any change of its source's signals** (primer): to keep the pick through a show-unused change but not through a reload, the source carries the report and `showUnused`, and the computation compares with `previous.source`. | No direct equivalent; a listener that inspects which property changed. |

## Technical choices to overrule

- **Name:** `showUnusedDesignRisks` on `railsOnTheMap` (the tab's model stays `showUnused`).
- **Show-unused now survives switching tabs** within a page visit, as pipes' show-unconnected does; before, it reset when the tab component was created again. A reload still starts it off.
- **The pick is kept only when show-unused alone changed** and the risk is still listed; any reload of the rail design risks lets it go, as before.
- **The tab computes the listing itself** rather than taking it as an input from `railsOnTheMap`, so the module's interface widens by the one switch only.
- **The page test was extended, not a new test written** (`page-evidence`: one test per journey); its name says the new behaviour.

## Checks

`check.sh spec` on the three specs; `check.sh web` ok; `check.sh e2e` ok (388 passed, 48 skipped), screenshots read on desktop and Android.
