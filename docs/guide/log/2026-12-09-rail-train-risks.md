# Rail design risks that depend on the trains

From the wayfinder map #260, ticket #267 "Which risks depend on the trains". Docs only, branch `docs/rail-terms`.

## What changed

- **BR-A27** in `docs/domain/business-rules.md`: how a train's route is predicted, and the design risks of one train, their order and where they're shown.
- **GLOSSARY.md**: route, room, passing siding, wait cycle.

## Why

- **Routes can be predicted** (research on #263): the game takes the shortest route, blind to other trains, and a timetable is a cycle, so every leg starts docked at a known station. Only the leg from where the train stands now is unknown, and it's ignored. A tie the game's tie-breaks don't settle is named, never guessed.
- **One wait cycle rule** instead of a kind per shape: two trains head-on, a ring filled, and three or more waiting in a circle are all blocks waiting on each other with enough trains to fill them.
- **Train risks only on the Trains tab**, with a count per train in its list for the overview; the layout risks of BR-A26 stay on Rail design (the owner's split from #266).
