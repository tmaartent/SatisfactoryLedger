# The review's findings on the floors (#551)

**Kind:** fix

The code review of spec #551's PR, fixed on `feat/551-review-fixes`.

## Behaviour, each with a test seen failing first

- **A lift counts on a slab only where it ends** (BR-W16). It was looked at as a row of points, so a long lift made a floor of an empty deck it passed through, if a point happened to fall just above it. Belts and pipes still count wherever they run. `LineInPlace` has a line's kind and places and knows where it can be on a slab. BR-W16 now says it.
- **The slab over most of the foundations** (BR-W15) counts each foundation below once. A deck of 2 x 2 shifted by half a foundation lies on nine and counted sixteen.
- **While a factory is edited in 3D, its own splitters and containers are drawn whole.** They shared the material of its belts, which is cut at a floor's edge, while a press still reached the part that wasn't drawn. The height slider does what it did.

**On a copy of the owner's world** all 72 factories have the same floors, roof and slabs as before, building for building. The table in `2026-12-30-floors-of-a-factory.md` was made again and stands.

## Time, measured last

`scripts/agent/owner-times.sh` on the copy of the owner's save with their 72 factories, `origin/main` and then the finished branch, with no other check running: the factories answer has a median of **1.52 s and 2.47 s, so 0.94 s extra**, inside the 1 s of ADR-0039. The first request after a start takes 1.8 and 3.6 s. As sent it grew from 0.05 to 0.16 MB. The map and the foundations answer take as long as before. This replaces the unpaired 0.58 and 0.79 s in `2026-12-30-floors-of-a-factory.md`, measured beside other work.

## One home each

- **Where a floor starts is in the factories answer:** every floor and the roof have an `underside`, and the web app's own calculation is gone (card 1 of `2026-12-30-deepen-what-the-floors-touched.md`). The foundations and the map answer didn't change. `whatIsShown` no longer needs the foundations, so choosing a floor doesn't wait for them; the test of a floor chosen before they came in is gone with that case.
- **The two undersides weren't the same.** For a deck of foundations of several thicknesses the web took the highest underside, the domain the lowest. The highest is right: a line is cut at the edge of what is shown, and at the lowest one, lines of the floor below would hang under the thinner part of the deck. The domain has that one now. Of the 324 edges on the owner's world, all are where the web app had them; the lowest would have moved 52.
- **The slab found most often** is picked by `MostOften`, for owners and floors. **A factory's own pieces** are `ownPieces` in `factory-outlines.ts`, for the highlight and the floors on the map.

## Names

- **Roof** and **Lift panel** are in the glossary. The code says *floor* and *stop*, no longer *storey*, and *lift* alone is the conveyor lift: `LiftPanelChoice`, `Stop`.
- `HeightCut` and `Cuts` have `keepsVisible`; `FactoryTraces` has `WithEachHubOpenedIntoItsPieces`.
- The two drawing scripts for floors have no comments; `scripts/agent/owner-drawing.sh` says what they time. The older scripts in `web/e2e/` still have theirs.

## Design

- **Owners:** where a floor starts moved to `Slabs`, with the rest of BR-W16. `what-is-shown.ts` asks for one thing less.
- **Interface wider than #551 agreed:** `underside` on a floor and on the roof.

## Shortcuts

- **`byHeight` stays in `what-is-shown.ts`:** the spec gives *what follows by height* to the web module. Its 5 cm has one home in the web app, `SameHeightCentimetres`; the domain's `Tolerance` is another.
- **A point is still a tuple** (`(double X, double Y)`, or with `Z`), in the footprints, the ground and the lines. No behaviour belongs to a point alone, and a type for it would touch every shape and its tests. The next architecture review can weigh it.
- **`cuts.lines.applyTo(…)` stays.** A layer has to say whether it draws lines or something lit up; a method on `Cuts` for each would only pass the call on.

## .NET points worth noticing

- **A lambda can take `Select`'s index by position:** `heights.Select(FloorAbove)` passes the height and its index to a local function with two parameters. Java's `Stream.map` has no index.
- **A record can have a body:** `LineInPlace` is one line of data with a computed, `internal` member, like a Java record with a package-private method.

## Technical choices to overrule

- **A floor's underside is the highest one of its slabs that lies below its height,** so a platform on it or a second tower a little higher doesn't move the edge.
