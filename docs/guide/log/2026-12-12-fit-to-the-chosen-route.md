# 2026-12-12 · Rails: choosing a train fits the map to its route

The owner, 2026-12-12, on PR #302: zoomed in (say on a standing train, at zoom 3), choosing another train left the map where it was, so its route could be off screen. Now choosing a train fits the map to its whole route.

## What was built

- **`RailLayer.routeBounds(rails, trainId)`**: the bounds of every track on the train's predicted legs, from their sampled curves; none for a train without a predicted leg (it has no route to show).
- **`MapPage.fitToChosenTrain`**, an effect on `chosenTrain`: fits those bounds with the same 48 px margin as a picked risk and the sidebar's cover taken off (`fitVisible`), zooming in no further than zoom 1. Letting go of a train (choosing it again) leaves the map where it is.
- **Page test:** the Trains journey pans the map half its width away from the route after the zoom-3 standing train, chooses Fluid Express, and checks its whole outline lies inside the map (`expectWholeRouteInView`, once the zoom has settled; a pixel of rounding allowed). Red on all four layouts before the change. The journey's title no longer mentions the window of blocks.
- **BR-A27**'s **Shown** says so.

## .NET points worth noticing

None: a web-only change. On the Angular side, the effect reads the rails with `untracked(...)`, so it runs only when the chosen train changes, not when the rails answer is fetched again. That's the signal-graph version of Spring's "listen to this event only": without it, every refresh of the rails would pull the map back to the route.

## Technical choices to overrule

- **Zoom 1 at most**, as for a picked risk, so a short route doesn't fill the screen at zoom 3.
- **Only the tracks**, not the stop markers, set the bounds; the stops sit on those tracks.
- **A picked risk still wins**: picking a risk after choosing a train zooms to the risk, as before.
