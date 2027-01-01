# Following an answer that isn't ready yet

**Kind:** fix

Card 4 of the architecture review of 2026-12-31. Its two likely bugs, 5 and 6, reproduced. So did the review's suspicion about the arrangement page, and one more found on the way: a single failed request ended every wait, not only that of the vehicles.

## What was built

- **A page that was left asks no more,** also when "not ready yet" comes in after that.
- **The vehicles stay** in their tab and on the map when a later request fails. Their fuel stops still say they are being worked out, and join once they are.
- **A page recovers by itself.** When a request fails before there is an answer, the page says why and keeps asking: after 2 seconds, then twice as long each time, up to 30 seconds. Before, it said "0 Unknown Error" until it was loaded again.
- **A failure that the analysis itself reports stays final,** and so does a page or snapshot that doesn't exist.
- **The arrangement page keeps following a run** that is being computed after a failed request.

Files, in `web/src/app/`:

- `shared/followed-answer.ts`: new; `whenAnalysed` and `delay` in `shared/problem.ts` are gone.
- Its callers: the flow analysis (`world/map/map-page.ts`, `world/area/area-page.ts`), a factory's findings (`world/factory-page.ts`), `world/vehicles/fleet.ts`, `world/vehicles/path-design-choice.ts`, `world/drones/drones-on-the-map.ts`, `world/rails/rail-analysis.ts` (rails and rail design), `world/design-risks/stored-design-risks.ts`, and the runs and the selected run in `world/arrangement/arrangement-page.ts`.
- `web/e2e/answers-that-recover.spec.ts`: the recovery in a browser.

## Points worth noticing

No .NET this time. In the primer:

- **Angular doesn't stop a resource whose params become empty.** It aborts the running question for other params, a reload and a page that is left, but not for `undefined`. The module checks it itself.
- **`HttpErrorResponse` isn't an `Error`.** It only looks like one, so `instanceof Error` is false.

## Design

`followedAnswer` owns the concept. In: the params, how to ask, and for some answers whether one is unfinished and what the next takes over from it. Out: the latest good answer, why there is none, whether it had to wait, and a reload. It hides the 202, the waiting times, which failures may pass, and stopping.

By the deletion test, that would come back in eight files. The families lost their own error texts and loops: an answer is ready, failed, or neither yet.

Power (#583) keeps its figures while new ones are made by calling an outdated answer unfinished.

## Shortcuts

- **Which failures may pass is told from the status and from a `code` in the problem,** in the web app. The deep version is an API that says so itself; that changes the contract.
- **`world/explain` and the other answers that never wait** (the map, factories, foundations) still use `resource` with their own error texts. They ask once, so they'd only share the message.

## Technical choices to overrule

- **The arrangement page's runs and its selected run each follow their own answer.** They used to be asked for together, so a run can now read as ready in the list up to 2 seconds before it is drawn. A run that is ready is no longer asked for again while another is computed.
- **"Had to wait" is part of the interface,** for the pipe design risks only: the map loads again to gain the head lifts.
- **No new message while old figures stay** after a failed request, as the owner decided.

## Measured for card 1

The open tab on the owner's world (their save of 2026-12-12, with permission, in the test database; headless Chromium, the median of three, from the click to the next picture):

| Tab | Opening it | Back to Info |
|---|---|---|
| Trains, Rail design, Drones | 0.01–0.05 s | 0.01–0.04 s |
| Factories, Arrangements, Resource nodes | 0.06–0.07 s | 0.28–0.34 s |
| Pipe design | 0.09–0.12 s | 0.27–0.30 s |
| Unused supply | 0.08–0.10 s | about 0.2 s |
| Unknown supply | 0.07–0.09 s | 0.06–0.08 s |

Without the owner's factories. The save has no vehicle paths, so the Vehicles tabs weren't measured.
