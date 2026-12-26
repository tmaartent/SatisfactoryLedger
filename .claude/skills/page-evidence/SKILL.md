---
name: page-evidence
description: Every feature the owner can see in the web app is asserted in a Playwright page test, and each view that looks different gets one screenshot as PR evidence. Use when building or changing anything visible in web/, and when writing that PR's Evidence.
---

## The rule

Each **feature** the owner can see (a list, a toggle, a popup, a marker, a phone layout) is asserted in a Playwright page test in `web/e2e/`, on recorded answers. Screenshots are expensive (four devices each, and the owner reads every one), and every test pays the page load again, so keep both few:

- **One test per journey, not per feature.** Features on the same page that follow from one another (open the tab, fold a kind, untick it, switch on the unconnected networks) go in one test that asserts each step. Before writing a new test, extend the one that already opens that page.
- **One screenshot per view that looks different.** Call `evidence(page, '<view>')` only when the screen differs from every other shot in the PR. `pr-evidence.sh` measures it: it refuses two shots that differ by less than 7% of their pixels on every device, and names the pair. Features that show in the same view share its shot: assert them all, then take it once. A checkbox ticked or a row folded is an assertion, not a screenshot.

A changed feature gets its test updated, keeping its shot's name.

## Writing the test

- Name the screenshot after the view in kebab-case: `pipe-design-tab`, `risk-popup`.
- Bring the page into that view (tab open, kind unticked, marker clicked), assert every feature it shows, then call `evidence()`; carry on in the same test to the next view.
- Pass `evidence()` the elements that show the feature: `evidence(page, 'kind-folds', tab(page))`, `evidence(page, 'risk-popup', page.locator('.leaflet-popup'))`. The shot stays the whole screen; only the comparison looks inside their boxes, so a change in a panel isn't drowned by the map. Without them the whole screen is compared.
- Every project (Android, iPhone, tablet, desktop) runs the test and saves its own shot. Gate a step with `phone(page)`, `touch(page)` or `tabLiesOverPage(page)` when it exists on some devices only; a skipped project shows as "–" in the table. A phone layout needs no shot of its own: the phone columns of the other shots already show it.
- Show rails and pipes on the **test worlds**' recorded answers in `web/e2e/fixtures/api.json` (`rails` for the Rail Test World and `pipes` for the Pipe Test World, in `web/e2e/api.ts`): the shot then shows what the owner built by sign. A state a fresh import never produces (pending, failed) is a route in the test, its body valid against the contract and a failure's reason a real error message (`Response status code does not indicate success: 500 (Internal Server Error).`), never an invented finding.
- **Recording anew** (a test world's save changed, or an answer's shape): `scripts/agent/record-e2e.sh` against this worktree's AppHost, brought up to date first (skill `apphost`), imports the worlds, records, and names the answers that changed. A test world built by sign is checked against the game with `scripts/agent/save-trains.sh` (its trains beside their nearest signs), and a truck test world with `scripts/agent/save-trucks.sh` (its truck stations with their per-vehicle fuel records, and its vehicles with their stops); a save is only read, so a name or a train is changed by the owner in the game.
- **A view that reads two answers** is also tested with the slower one (nearly always the map's) held back: `holdBack(page, /\/map$/)` in `web/e2e/api.ts` returns the function that lets it in. Assert what the view shows and does before and after. The recorded answers come at once, the owner's take seconds.
- Map helpers for a test (`mapStoppedMoving`, `panUntilOutOfView`, `clearOfTheLegendAndTheFocus`, `zoomIn`, …) are in `web/e2e/map.ts`.
- Any other state the recorded answers can't show: edit the answer in `api.json` so it stays valid against the contract, and name that in the step log.
- Prior art: `web/e2e/layout.spec.ts`.

## The owner's world on a phone

`scripts/agent/slow-phone.sh [path]` opens a page of the running AppHost as a phone at 10 Mbit/s, and lists each API answer with its size and when it was in. Bring the app up to date first (skill `apphost`): it serves the last build. The script fails on a large answer that isn't compressed and on a raw id on the page. Run it when an API answer's shape changes or a view waits for another answer, and put the sizes in the step log.

## The PR's evidence

1. `scripts/agent/check.sh e2e <spec files>`, with the files whose `evidence()` calls the branch adds or whose pages it changes, takes the screenshots on all four devices, and names any near-duplicate pair among this branch's (`evidence-alike`): merge each into one `evidence()` call before going on.
2. Open each new or changed shot with `Read`, on desktop and one phone. Done when each shows the view its name says, in a state the app can really be in, as the owner would read it: not zoomed into a corner, no leftover tooltip, the feature in view.

   On the phone, the feature also sits in the part of the screen an open tab, sheet or legend leaves free, large enough to use. Where they cover it, fix the layout and take the shot again.
3. `scripts/agent/pr-evidence.sh --into-body <pr>` refuses near-duplicate shots as step 1 does (with any names given added), then publishes the screenshots whose `evidence()` call the PR adds, and puts their table, a column per device, into the PR's **Evidence** section as the After: in place of the body's table or a line `<!-- evidence -->`, else under the heading. For a changed view whose test already existed, add its name after the PR number. Without `--into-body` it prints the table instead.
