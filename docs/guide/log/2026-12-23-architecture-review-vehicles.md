# 2026-12-23 · The architecture review after the vehicles on the map

A docs-only step: `/improve-codebase-architecture`, 27 step logs after the last review closed.

## What changed

- **The review**, `docs/architecture/reviews/2026-12-22.md`: eight cards. Two were decided with the owner, and the other six are candidates without an issue.
- **Card 1, one layer module in the 3D view:** #426, between #417 and the tickets that add vehicle risks to the 3D view (#423, #424).
- **Card 6, pipe risks join the shared risk modules:** #428, after #403. #416 and module 1 of #403 now say that a kind can carry its own *not checked because*, since #422 needs it.
- **A possible leak**, seen while reading and not measured: #427.

## Technical choices to overrule

- **The six open cards have no issues.** They live in the review until you pick one.
- **The before and after diagrams aren't kept.** They're in the HTML report in the temp folder of your machine; the review has the text of every card.
