# One description of a rail piece

Card 4 of the [2026-12-18 architecture review](../../architecture/reviews/2026-12-18.md). The map's tooltips and the 3D Info panel worded the same **rail pieces** twice, and already disagreed. For a buffer stop the map said *Closes this track end* and the 3D panel *Closes the end of a 120 m track*. For a signal the map said *A signal error: see Rail design* and the 3D panel *In error*. The web also guessed a buffer stop's track by nearest end, though the server knew it.

You decided the wording in `/grill-with-docs`, and it's in the card's status. *Rail piece* is now in the glossary.

## What was built, and how

- **The server** names the track a buffer stop closes:
  - `BufferStopResult` (`World.Contracts/Rails`) and `BufferStopResponse` gain `Track`, from `stop.End.Track` in `RailShapes`.
  - `RailShapesToMap` copies it into `/map`.
  - The rails result goes to version 3, so every snapshot's rails are worked out again at the next start (ADR-0037).
  - `/rails` doesn't carry buffer stops, so only `/map` changed.
  - The e2e answers were recorded again from a worktree's own AppHost. Only the Train Test World's `/map` changed.
- **`railPieceText(piece, facts)`** (new, `web/src/app/world/rails/rail-piece-text.ts`) works like `limit-text.ts`. It takes a rail piece: track, signal, buffer stop, train station, platform or switch. Its facts are all the tracks, the track looks, and each signal's errors. It answers `{ title, status, lines }`:
  - **Track:** *Track*, then *120 m long*, its block (or the legend, or *In no block*) and its network.
  - **Signal:** its name, then *One of a two-way pair* when it is, then a line per signal error, *No exit signal: see Rail design*. The first error is its status. A signal with no error shows nothing more.
  - **Buffer stop:** *Closes the end of a 120 m track*, followed by that track's block and network.
  - **Train station:** its name and *Platforms in their row: …*.
  - **Platform:** *Freight platform 2 of 3 of Name*, then *Built turned round…* when it is, then the row.
  - **Switch:** *Leads to 3 tracks*.
- **The rail analysis** (`rails/rail-analysis.ts`) answers `signalErrors` in place of `signalsInError`. It maps each signal to the titles of the listed rail design risks it is in error in. As before, only the risks the Rail design tab lists count, and *show unused* decides which those are.
- **The map** (`rails/rail-layer.ts`) lays each tooltip out from the description: the title bold, then the status and lines, each escaped. Its own names tables and wording are gone.
- **The 3D view** (`area/rails-in-the-scene.ts`) keeps only finding the pressed piece and its buildable. `trackEndingAt`, the nearest-end guess, is gone. The scene's panel type is now `PickedRailPiece`, apart from the description's `RailPiece`.

## Tests

- **New, at the module's interface:** `rail-piece-text.spec.ts`, 10 tests: each piece, a track in no block, a station with no platforms, a signal with and without errors, a platform built turned round.
- **.NET:** `WorldMapTests.A_buffer_stop_is_on_the_map_with_the_track_it_closes`. `RailKindsTests` pins the kind texts to version 3; the texts are unchanged.
- **Changed for the new wording:** three tests in `rails-in-the-scene.spec.ts` (the signal with and without errors, and the empty platform's title). Their fixtures gained the risk kind's title and the buffer stop's track. One new test in `rails-on-the-map.spec.ts` checks that a red signal's tooltip names its error.
- **e2e:** the Rail design journey now hovers a red signal and expects *…: see Rail design*. 420 passed, and no screenshot changed.
- `check all`: green.

## Review

`/code-review` (spec on the main model, standards on Sonnet) found:

- **Fixed:**
  - The web commit was titled `refactor` though its wording changes what you see. It's `feat` now.
  - A signal listed its errors before *One of a two-way pair*. The order is now as you worded it.
  - The 3D view looked a buffer stop's track up among the tracks in the area only. It now looks among all of them.
  - Two types were both named `RailPiece`. The map's signal took a separate `inError` its facts already knew.
- **Left:**
  - `described` in the scene repeats a find per kind. It's the hit-to-piece lookup, and short.
  - `RailLayer.draw` still takes `looks` and `signalErrors` apart and bundles them itself. Its other callers' shape didn't change with this card.

## Points worth noticing

- **.NET, now in the primer:** a record that gains a constructor parameter reads old JSON with that parameter's default, `null` even for a `string`. This is why the rails version goes up: an older stored result is never answered, only worked out again. Jackson does the same unless `FAIL_ON_NULL_CREATOR_PROPERTIES` is on.

## Design

- **Owner of the concept:** *the description of a rail piece* (`railPieceText`) owns how every rail piece is put into words. The map's tooltip and the 3D panel are its two adapters, so its seam is real.
- **Deletion test:** delete it and the wording goes back into both views, twice, as before.
- **Interface:** as agreed, a title, a status and lines from the facts the server sends. `signalErrors` widens the rail analysis, from a set to the titles. The description needs them, and the red marker still asks only whether a signal is in the map.

## Shortcuts

- **The buffer stop's tooltip on the map isn't checked in e2e.** No buffer stop on the rail markers journey's view is on screen, so hovering one needs a pan to it first. The wording is tested at the module and through the 3D view's spec. The deep version pans to a buffer stop in that journey.
- **A freight or fluid platform's 3D panel** stays the world flow's building panel. Its place in its station there is carried to the next architecture review, as you decided.

## Technical choices to overrule

- **The platform's row is in every platform's description**, so the map's platform tooltip gains *Platforms in their row: …*. The card has it only in 3D. Keeping one description meant either adding it on the map too or putting it together in the 3D view. Say if the map should go without it.
- **The map's tooltips are laid out on lines.** The station's name now sits under *Train station*, not beside it. The track's length is *120 m long* under *Track*, not *Track · 120 m*.
- **A buffer stop whose track isn't found** says *Closes a track end*. Neither view should meet one.
- **The tooltip text is escaped**, the legend and network included; they weren't before.
- **The e2e answers were recorded in a throwaway worktree** (`satisfactory-ledger-record`) with its own AppHost, as `record-e2e.sh` requires. Your AppHost in the main checkout was stopped for the build and started again afterwards, on this branch.
