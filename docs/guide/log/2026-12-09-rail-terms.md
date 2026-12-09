# The rail network's terms

From the wayfinder map #260, ticket #264 "The rail network in the world graph, and its terms". Docs only, branch `docs/rail-terms`.

## What changed

- **GLOSSARY.md has a Rail network section**: rail layout, rail network, track, track end, switch, buffer stop, dead end, junction, turning loop, block and path signal, block, path block, two-way track, train station, platform, train, train length, timetable, two-headed train.
- **Design Risk widens** from pipe networks to pipe or rail networks. Each kind names its source: the Pipeline Manual's page, or the game's own signal error or the wiki's page.

## Why

- **The rail layout sits next to the world graph, not in it.** A connection in the world graph means items move from an output to an input. The solver, tracing, factory members and the counts all read it that way. A track moves nothing by itself, and factory tracing would walk across the whole rail network. If rates by timetable are ever predicted, that adds station-to-station connections to the graph; the tracks stay out. Pipes set the pattern (`PipeLayout`).
- **Words already taken keep their meaning**: Station (the flow's, freight platforms included), loop (the flow's), crossing (the belt floor's), segment and section (supply lines). Hence train station, turning loop and junction.
- **Blocks and train length aren't in the save** (research on #261): blocks are worked out from the signals, and a vehicle is 16 m, the wiki's figure.
