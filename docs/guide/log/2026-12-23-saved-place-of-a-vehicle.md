# 2026-12-23 · The saved place of a vehicle

A grilling with the owner, and the spec that came out of it: #439, vehicles on the map and in 3D at their saved place. No code yet.

## What was decided

- **Vehicles are drawn where they stood when the game was saved.** `GLOSSARY.md` said we don't read where a vehicle is; it now has the term **saved place**.
- **A click works both ways:** a vehicle leads to its row in the list, and a vehicle path to the vehicles whose route drives over it.
- **Trains** are an issue of their own, #438.

## Points worth noticing

- **The save's "current path segment" of a vehicle isn't where it stands.** In the Truck Test World it lies up to 36 m away, while each vehicle's own position is at most 0.1 m from a path. This was measured before the spec was written, so the spec uses the position.

## Technical choices to overrule

- **The saved place goes through `/map`**, not the stored `vehicles` result: no risk uses it, so no analysis has to run again. The stored result would have kept everything about a vehicle in one answer.
