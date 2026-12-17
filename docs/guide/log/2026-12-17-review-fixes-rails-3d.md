# Review fixes for spec #357, rails in the 3D view

The code review of PR #369 left nine findings; the owner added two decisions while they were fixed. Branch `fix/357-review` from `feat/357-rails-in-3d`, one commit per finding or per area.

## What was built, and how

1. **No comment in `map-page.scss`.** The two lines over `.pipe-design { overflow-anchor: none }` went; the property says what it does.
2. **One `PositionOf`.** `RailShapesToMap` (the `/map` rail shapes) calls `RailsResultToResponse.PositionOf` instead of its own copy, as `RailsResultToDesignRisks` already calls `DesignRiskPositionOf`.
3. **One pair of track ends.** `RailShapes.Of` reads a station's and a platform's two ends through `EndsOf(layout, track)`.
4. **Narrower exports.** `areaAroundPlace` (`see-in-3d.ts`) and `carPieces` with `CarPiece` (`standing-train.ts`) aren't exported any more. Their tests go through `linkTo` and `standingCars`, which now also check the car kinds.
5. **Presses pass through the rails while a factory is defined (story 21).** `RailsView` gets `defining`; while it's true, `hitBy` answers `null` and `pointAt` shows no card, so `listenForClicks` goes on to `draft.choose(...)`. The area page passes `draft.defining`.
6. **A buffer stop says which track end it closes (story 20).** Its Info reads *Closes the end of a 70 m track*, then the track's block (or *Blocks: being worked out*) and rail network, through the same `blockAndNetwork` lines as a track's Info. The track is the one whose end lies nearest the buffer stop (`trackEndingAt`).
7. **A station crossing the area is drawn (story 15).** `railsInArea` keeps a station when any point of it or of its platforms lies in the area, the any-point rule its tracks follow.
8. **A snapshot imported before rails were read (story 48).** New page test in `rails-3d.spec.ts`, on the recordings with routed answers as the map's test does: no rail key, no station orange in the view, and both rail tabs say *The … risks weren't checked: <reason>*. The 3D Trains tab said *No train risk lies in this area* there, so `area-page.html` now gives the reason in both tabs.
9. **The risk card on a phone (story 35).** With the tab folded (`collapsed`), `sidebar.current()` keeps its key, so the risk stays lit and a tap reaches `pointAt`. It already worked; the page test now folds the Trains tab where it covers the view, and asserts the card on every project, phones included.
10. **The owner's decision: the 3D Trains tab lists only trains with a risk of their own in the area.** `trainsInArea` drops a train once its in-area risks are empty. Held-up trains are still named in the risk's details and their routes are still drawn: `TrainReport` carries `allTrains` (in place of `colours`), and `TrainsTab` takes an `allTrains` input (in place of `colours`) for names and colours. ADR-0024's amendment says so.
11. **The owner's decision: no train near the train station orange.** `train-colours.ts` drops `#ff8a65`, which sits on the hue of the station's `#ff7043`; five colours are left, on the map and in 3D. T1 Wrong 1 of the Train Test World is now green `#9ccc65`, and the pinned colours moved with it.

Confirmed as built, left alone: routes cut per track (the belts' edge rule).

## .NET points worth noticing

- **`internal static` as the package-private helper.** `PositionOf` went from `private` to `internal` so the map's mapper in the same assembly can call it, like a package-private static in Java. The `World` project stays the boundary: nothing outside it sees it.

## Design

- **Rails in the scene** owns whether a rail piece takes a press, so "not while defining" is asked of it (`defining` on `RailsView`), not decided in the page beside it. The page still decides what a press on a machine does.
- **The Trains tab's** interface stays the same width: `allTrains` replaces `colours`, which was there for the same reason (it lists some trains, coloured and named among all).
- **Rail shapes**: no interface change; the duplicate moved home.

## Shortcuts

- **Which track a buffer stop closes is found on the web, by nearest end.** The deep version is a `track` on `BufferStopResponse`, from `BufferStop.End` in `RailShapes`. That changes the `/map` and `/rails` contracts and needs the e2e answers recorded again, against an AppHost this run couldn't start (port 22221 is another worktree's). Card it for the next architecture review.
- **Story 21's page test** presses a station while defining; the recordings hold no track over a machine, so the track-over-a-machine case is only in Vitest (`rails-in-the-scene.spec.ts`).

## Technical choices to overrule

- **"Near the station orange" is a hue under 25° away**, in `train-colours.spec.ts`. Only `#ff8a65` (0° away) fell inside; amber `#ffca28` (31°) and pink `#f06292` (34°) stay. The palette shrinks to five rather than gaining a replacement.
- **The buffer stop's line** reads *Closes the end of a N m track*, naming the track by its length, since a track has no name.
- **While defining, the risk card doesn't open** either, so a tap on a lit risk reaches the machines.
- **The rail tabs' not-checked text** is the area page's intro line, not a change to the shared tabs.
- **Story 48's view check** looks for no station orange and no rail key; neutral grey also lights buildings, so it isn't counted.
