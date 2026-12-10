# Unused rail networks

Risks on a rail network no train's timetable stops on are marked unused and shown only when asked for (BR-A26, ticket #286 of spec #272), as BR-A24 does for unconnected pipe networks.

## What was built

- **Domain:** `RailDesignRisks.Find` marks each risk `Unused` when its first track lies on a network that `RailLayout.TrainsStoppingOn(network)` returns no train for. That method is #285's count, lifted out of `StructuralDeadlocks.RingsOfBlocks` and reused by both. The API already carried `unused`; the endpoint now answers it truthfully (no change to `api/openapi.json`).
- **Web:** the Rail design tab gets a checkbox ("Show N more on unused rail networks (no train stops on them)"), off by default and on each visit (the tab's own signal, so leaving the tab and coming back resets it), absent when nothing is hidden. The chips and per-kind counts follow what is listed; a shown risk on an unused network says "unused". Hiding again lets go of a picked risk the toggle hides.

Files: `World.Domain/Rails/RailDesignRisks.cs`, `RailLayout.cs`, `StructuralDeadlocks.cs`; `web/src/app/world/rails/rail-design-tab.{ts,html,scss,spec.ts}`; `web/e2e/rail-design.spec.ts`. Tests: `World.Domain.Tests/Rails/UnusedRailNetworkTests.cs` (new; replaces "not marked unused yet" in `RailDesignRisksTests.cs`), `World.Tests/RailDesignRisksTests.cs` (the endpoint answers `unused`; its lonely test network has no train).

## Recorded answers

Not regenerated: the journey adds a dead end marked `unused` to the routed answer with `page.route`, and asserts the toggle, the counts and the marking. One new screenshot, `rail-design-unused` (toggle on).

## .NET points worth noticing

- **`record with`**: `risk with { Unused = ... }` copies a record changing one init property, so the rules keep building risks with `Unused: false` and `Find` marks them in one place. Java's records have no `with`; you'd write a wither or rebuild the record. TypeScript: `{ ...risk, unused }`.

## Design

- **Owner:** World.Domain's rail layout; `RailDesignRisks.Find` keeps its interface.
- **Interfaces that change:** `RailLayout.TrainsStoppingOn(RailNetwork)` is new (public, beside `TimetableOf`).
- **Deletion test:** the method earns its place: two callers (ring of blocks, unused marking) would otherwise each hold the same timetable-stops-on-a-station walk.

## Technical choices to overrule

- **A risk is on the network of its first track** (`Tracks[0]`); every risk's tracks lie on one network.
- **A network with no train stopping on it is unused,** also one with no station at all.
- **The map still draws signals in error red when their risk is hidden:** the game does too, whatever the list shows.
- **The toggle lives in `RailDesignTab`** (not the map page, as the Pipe one does), so it resets on each visit without more wiring.
