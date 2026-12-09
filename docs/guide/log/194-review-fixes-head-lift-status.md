# Step 194 · Review fixes for the head lift status

The code review of spec #248's integration branch (`feat/head-lift-status`, tickets #249 and #250) found seven things. This step fixes them on `fix/248-review`. One behaviour changes: the map keeps a focused piece's tooltip open when it draws again (finding g).

## What changed, per finding

- **a. One home for BR-A22's tolerance** (`World.Domain/Pipes/HeadLift.cs`): `HeadLift.Clears(reach, top)` says whether a reach gets fluid over a top, counting 0.05 m above as under. `StatusOf` asks it at the design and the max reach, and `DesignRisks.NetworkView` asks it in `IsReached` (pipes only unpowered pumps lift, room left without a pump) and in `ShortOfTheTop` (a buffer too high to fill). `HeadLift.Tolerance` is private again, and `NetworkView` has no tolerance of its own. Step 191's "thresholds live in one place" now holds.
- **b. One walk per reach:** `HeadLift.Statuses` has a second overload that takes the reaches at the design and at the max. `DesignRisks.ReachesOf` walks the network once for each and passes them in, where it used to walk four times. The map keeps the overload that walks.
- **c. One lookup:** `HeightLeftNearTheLimit` and `HowFarShortOfHeadLift` are one `NetworkView.HeadLiftMetres(pipe, status)`; `RisksOf` asks it for near the limit and for short of head lift.
- **d. `marked` is `shortOfHeadLift`** (`web/src/app/world/map/map-model.ts`): `headLiftLook` derives it from the status, so the per-status table holds only the colour and the sentence. `map-page.ts` draws a short pipe thicker by it. The area code reads only the colour and the sentence, so it didn't change.
- **e. The 10 pipes pinned** (`World.Tests/DesignRisksTests.cs`): on the Pipe Test World, with Nitrogen Gas known as a gas as the app's catalog has it, the pipes short of head lift are exactly the 10 the recorded map answer from before spec #248 has with a negative `headLiftToSpare` (commit `715e5bf`). Without Nitrogen Gas known as a gas, the tests' catalog makes 34 Nitrogen Gas pipes short too; the map and the design risks agree on those, and the existing test covers that.
- **f. The 3D view's sentence** (`web/e2e/pipe-design-3d.spec.ts`, the short of head lift journey): after unticking the kind, the test clicks a pixel of the orange tube, opens Info and finds "Head lift: 4 m short: fluid may not get across". The recorded answers have no near-the-limit pipe with a number above 0 (both have 0 m left), so `head-lift-near-the-limit` stays on "10 wrong". The missing blank line in `pipe-design.spec.ts` is in.
- **g. The flaky tooltip** (below).

## g. Why the tooltip closed

Loop: the journey on `phone-iphone`, 24 times on 12 workers. 8 of 24 failed in `evidence()` as in the full run.

Probes showed the order: the world arrives, the map draws the pipes, `focusOnBuildable` opens the focused pipe's tooltip, the test sees it, and then the analysis arrives. `drawConveyors` reads `bottlenecks()` and `pipeFlows()`, both from the analysis, so its effect runs again and `clearLayers()` removes the old lines with their open tooltip. `focusOnBuildable` doesn't run again (the world and the focus didn't change), so nothing reopens it. Under load the analysis lands between `toContainText` and `boundingBox`. Alone it usually lands first. The same happens to a focused machine, provider or consumer: their draws read the analysis too.

Fix (`map-page.ts`): the four draws that replace shapes run inside `keepingItsTooltipOpen`, which notes the shape whose tooltip is open and where, draws, and opens the new shape's tooltip at that point. The journey holds the analysis back until the near-the-limit tooltip shows, lets it through, and checks the tooltip is still there. Red without the fix 4 of 4, green with it; the original loop is 24 of 24.

## Design

- **Owner of the concept:** `HeadLift` (`World.Domain/Pipes`). Its interface swaps `Tolerance` for `Clears` and gains a `Statuses` overload. Deletion test for `Clears`: delete it and the tolerance and its two comparisons come back in `DesignRisks`. The overload: delete it and `DesignRisks` walks the network twice more, or computes statuses itself.
- `DesignRisks` keeps its interface; `HeadLiftMetres` is private to `NetworkView`.
- `keepingItsTooltipOpen` is private to `MapPage`.

## .NET, Angular and Leaflet points

- **A constant pattern needs a constant:** `is { Status: HeadLiftStatus.NearTheLimit }` works, `is { Status: status }` with a parameter doesn't compile. `HeadLiftMetres` binds the value (`is { } headLift`) and compares after. Java's `switch` `case` labels have the same rule. Primer row updated.
- **An effect reruns on any signal it read:** `drawConveyors` read the analysis for bottlenecks, so the analysis arriving redraws every line, as a Spring `@EventListener` would fire on any event of its type. See the primer's *Redrawing a Leaflet layer closes its open tooltip* and *Holding an answer back in a test*.

## Technical choices to overrule

- **Names:** `HeadLift.Clears(reach, top)`, `NetworkView.HeadLiftMetres(pipe, status)`, `shortOfHeadLift` on the look, `keepingItsTooltipOpen`.
- **The tooltip reopens only if it was open** before the draw, so a tooltip the user closed stays closed.
- **The 3D test clicks the middle orange pixel** of a screenshot to pick the tube: the view has no other way to select a pipe.
- **The journey waits 500 ms after the analysis answer** for Angular to run the effects before it checks the tooltip again.
