# Step 178 · Rule 30 checks the whole feed line

Ticket #227 of the spec *Pipe design risks: the feed line, heaps and the factory page* (#225). Branch `feat/227-rule-30-feed-line`, on the integration branch `feat/pipe-design-feed-line-heaps`.

## What changed

- **Rule 30, *A feed pipe below the input* (p. 13), checks an input's whole feed line**, not only its own pipe. For each input on a liquid network, the feed line is its own pipe and the pipes on the routes to every other input of the network whose end is within 1 m of its height. A pipe on it whose bottom is more than 1 m below the input is the risk, with the number "dips below the input" in metres. A pipe on several inputs' feed lines is reported once, with its deepest dip. Gas lines are skipped as before; a riser is never on a feed line, so head lift (BR-A22) keeps judging it.
- **`DesignRisks.NetworkView`**: `DipBelowItsInput` became `DipBelowItsFeedLine`, read from `FeedLineDips`, a lazy map from pipe to deepest dip, worked out once per network. `RoutesFrom` is a breadth-first walk from an input's pipe that remembers where it came from; `RouteTo` walks back. The constant `Dip` became `FeedLineTolerance`: the 1 m band between inputs and the 1 m dip are one constant.
- **The summary** (`DesignRiskTexts`): "The feed line to machines at one height runs more than 1 m below their inputs, so fluid has to climb back up into them." Pages "p. 13". The same text in the recorded answers (`web/e2e/fixtures/api.json`), so the page tests show what the API now says.
- **BR-A24** describes the feed line, the riser and the deepest dip.
- **Tests, Seam 2** (new): `HandMadeLayout`, a builder for hand-made `PipeLayout`s in the World domain tests (pipes with a bottom, junctions, lines of links, inputs and outputs with their end height; networks worked out from the links; every fact known), modelled on `HeadLiftTests`. Ticket #230 reuses it. `FeedLineTests`: a dip of 2 m between two inputs at one height is reported; a riser into a level feed line isn't; inputs 0.8 m apart are one feed line, 2 m apart are not; a dip of exactly 1 m isn't reported; a pipe on three inputs' feed lines is reported once with the deepest dip; a gas line isn't checked.
- **Seam 1**: the Pipe Test World test is renamed for the feed line; its rows (`6 Wrong`, `20 Right`, `21 right` hit, `30 right` doesn't) keep their results.

## The owner's world

A throwaway test (not committed) ran `SnapshotDesignRisks.For` on the owner's newest big save, `Desert Start Cleaned_autosave_2.sav` (7 Dec, 21:25), before and after the change: **12 rule 30 hits before, the same 12 pipes after, each 2 m below its input. 0 new hits**, as the spec's count predicted.

## Technical choices to overrule

- **"The route" between two inputs is the one with the fewest pieces** (breadth-first), walked both ways through pumps and valves. On a network without loops it's the only route; on a loop, the longer way round isn't on the feed line. The alternative, every piece on any route between the two, would take in the far side of a loop back.
- **Every input with an end height counts, stations' too**, as the old rule did (it took any end that doesn't put in). The ticket says "machine input"; leaving stations out would change no hit in the owner's world or the test world today.
- **No `30 wrong` row in the Pipe Test World test.** The fixture save has no `30 wrong` sign yet; ticket #226 refreshes the fixture, and the row goes in with it.
- **The builder fills in every fact as known** (`KnownPipeFacts` all set), and no head-lift heights or outputs: the tests that need them (#230) add a method.

## Design

The module that owns the concept is the World domain's pipe design risks (`DesignRisks`). Its interface is unchanged: a `PipeLayout` in, a `DesignRiskReport` out; rule 30 keeps its kind and changes what it measures. The new code lives inside `NetworkView`, beside the other walks over a network. Deletion test: deleting `FeedLineDips` would leave rule 30 looking at an input's own pipe only, the gap the spec closes; deleting `HandMadeLayout` would put eight constructor arguments into every Seam 2 test.
