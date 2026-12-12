# 2026-12-12 · Rails: the outline after each path block is gone

The owner, 2026-12-12, on PR #302, with a phone screenshot of Ficsite Trigons: "What are the white sections?" They were the chosen train's outline after each path block, where it would stand (white) and its tail in the junction (red), kept on purpose in #303. Since a *doesn't fit after a path signal* risk now needs the tail to hold another train up, the map drew red tails on a train whose list said 0 risks. The owner chose to drop the outline: picking a risk already draws the train car by car where it stops.

## What went

- **`RailLayer.draw`** no longer draws `afterPathBlocks` for the chosen train; `drawSpans`, `StandsColour` and the track lookup it needed are gone. `afterPathBlocks` stays in the API: a picked risk's standing train is found there.
- **Page test:** the Trains journey no longer counts `route-stands` and `route-tail` paths or takes the `train-stands-after-path-block` screenshot; it checks that clearing the pick leaves no standing drawn.
- **BR-A27**'s **Shown** says so.

## .NET points worth noticing

None: a web-only change.

## Technical choices to overrule

- **`afterPathBlocks` kept in the API** for every standing, not only the risky ones: the web picks the standing by the risk's signal, and a smaller answer isn't needed yet.
