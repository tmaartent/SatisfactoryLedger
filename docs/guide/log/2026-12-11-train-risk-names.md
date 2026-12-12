# Train risk names that say what happens to the train

The owner found "Too long after a path signal" read backwards (the train is too long, not the time) and "Passing siding too short" unclear, *passing siding* being a railway term players don't use. Decided in the conversation, added to PR #302.

## What changed

- **Passing lane** replaces *passing siding* as the term (`GLOSSARY.md`, *passing siding* now under _Avoid_; BR-A27; the Rail design tab's advice for two-way track split into blocks).
- **The two kinds**, named after what happens to the train: *Train doesn't fit after a path signal* (was *Too long after a path signal*) and *Train doesn't fit in a passing lane* (was *Passing siding too short*). The enum values follow (`DoesNotFitAfterPathSignal`, `DoesNotFitInPassingLane`, and so the contract's `doesNotFitAfterPathSignal`, `doesNotFitInPassingLane`), as do `PassingLaneRoom` and the test classes. The passing lane's summary now says its tail blocks the single track the oncoming train needs.
- **The wait cycle's summary** still said "at least as many trains' routes on them as there are blocks", the rule before 2026-12-11; it now says each block has a train of its own that may stop there waiting for the next.
- The recorded answers in `web/e2e/fixtures/api.json` and the specs that quote the titles follow. Step logs keep the old names, as history.

## Technical choices to overrule

- **The enum values are renamed too**, not only the titles: the API is unreleased on this PR, so the contract's names can still follow the domain's.
- **The strings with an apostrophe** are double-quoted in the specs, as Prettier writes them.
