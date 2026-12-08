# Step 167: the stale rules superseded

Docs and tests only.

**What changed.** #147 opened one issue per rule no test carried (#158–#195). 37 of the 38 were rules ADR-0012 had put on hold or marked for rewriting when the project turned to diagnosing the save file: blueprint design (BR-B), factories placed from blueprints (BR-F), the abstract supply line (BR-S) and layout suggestions (BR-P). No code implements them. The owner decided on 2026-12-08 to supersede them, BR-B10 (power shards) included. They're marked `*Superseded 2026-12-08: …*` in `docs/domain/business-rules.md`, which the rule-coverage check already skips, and their issues are closed as not planned.

Four were live and already tested, only without a trait: BR-B2 and BR-B9 (`BuildableRatesTests`, `ClockSpeedTests`, `SaveFileReaderTests`), BR-W6 (`FactoryHandoversTests`) and BR-F5 (`MoreCapacityTests`). They now carry it, and their issues are closed as done.

`untested-rules.txt` is empty: every live rule has a test.
