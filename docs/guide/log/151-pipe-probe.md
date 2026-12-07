# Step 151 · The pipe design probe

> **Retired in step 161** (#156): the design-risks endpoint answers what the probe did, and the tool, its skill and its `InternalsVisibleTo` grants are gone. This log keeps its story; the commands below no longer run.

The probe task on the map *Pipe design risks from the Pipeline Manual* (issue #105): count each manual rule chosen for the first spec on the owner's world, before the spec is written. Branch `feat/pipe-probe`. It finishes the save-reader commit parked there on 2026-11-29 (pump power lines, valve direction and flow limit, snapshot version 16).

## What was built

`tools/SatisfactoryLedger.PipeProbe`, a console tool run by hand:

```bash
dotnet run --project tools/SatisfactoryLedger.PipeProbe -- "<save>.sav" [samples per rule, default 5]
```

It reads the save with the app's `SaveFileReader`, makes the snapshot an import makes (`SnapshotDocument.Create`, through JSON and back), and runs eleven checks: rules 6, 7, 10, 14, 17, 20, 21, 23, 24 + 32, 30 and 33 of the Pipeline Manual. It also runs the counts #105 asks for the fog: junctions whose branches climb to different heights, short networks with height gaps, and the recipes with two fluid outputs. It prints Markdown: per rule a count, notes that say how to read it, and sample places in metres to check in the game. Places are the game's own coordinates; a height in a rule is measured from the lowest fluid output's pipe end in that network, where a head lift starts from, so a pipe 11 m above its extractor reads "+11.0 m". Each network is named by the text of the nearest sign within 25 m ("17 wrong"): the save reader now reads signs (`SavedWorld.Signs`, a sign's `Name` text element), for tools only; the snapshot doesn't carry them. Every hit says its network, and whether any fluid output feeds that network.

Beside the rules, two views of the networks themselves answer "did I build it right?" on the test world: `--networks` prints one line per network, and `--network "<sign text>"` prints every machine and piece of the networks that sign names, with clocks and rates on paper, the machines' input and output buffers, each junction arm's height against its centre and what lies beyond it, and a pump's or valve's direction (`NetworkReport.cs`). The project skill `.claude/skills/pipe-probe` says when to run which view and how to read it, so a session no longer writes a throwaway diagnostic for each question.

The Catalog comes from the Docs file and the node table the Catalog's tests read (`en-US.json`, `resource-nodes.json`). The Catalog's own translator turns them into a `CatalogCopy`, the way `CatalogQueries` turns its rows into contracts. A pump's max head lift (`mMaxPressure`, 22 and 55 m) isn't in the Catalog yet, so the probe reads it from the Docs file's JSON itself (`ProbeCatalog.ReadMaxPressures`).

## How

| File | What it does |
|---|---|
| `ProbeCatalog.cs` | The Catalog from the Docs file, and the in-game names to point at things with. |
| `PipeWorld.cs` | The snapshot's pipe networks indexed for the rules: links, which buildings feed a piece and which a piece feeds, heights, rates per minute from recipes, extractors and generators. One definition of a fluid output, as BR-A22 has it. |
| `PipeReach.cs`, `ReachScenario.cs`, `BufferFill.cs` | A copy of BR-A22's walk (`HeadLift.Reaches`) with what the rules change: 12 m at an output and `mMaxPressure` at a pump (rule 10), a buffer lifts its fill times its height (rule 18), and an unpowered pump lifts 0 m, used only in rule 6's own comparison. |
| `HeadLiftRules.cs` | Rules 6, 10 and 17. |
| `TopologyRules.cs` | Rules 7, 14, 20, 21, 23, and 24 with 32; junctions whose branches climb to different heights. |
| `FlowRules.cs` | Rules 30 and 33, and the short networks with height gaps. |
| `Hit.cs`, `RuleResult.cs`, `ShortCounts.cs`, `Program.cs` | What a check returns, and the report. |
| `NetworkReport.cs` | The `--networks` and `--network` views. |

Outside the tool: `InternalsVisibleTo` for the probe in `SatisfactoryLedger.World.csproj` and `SatisfactoryLedger.Catalog.csproj`, and the project in `SatisfactoryLedger.slnx`.

**Checked against the app:** the *today* scenario must give the app's own count of pipes short of head lift (`PipeHeadLifts.ToSpare`), and it does (4 = 4 on the owner's world). That's what showed the first version counted a fluid freight platform differently from BR-A22.

**A save-reader fix the test world found:** the game leaves a property out of the save when it holds its default value, so the pipe network numbered 0 is saved without `mPipeNetworkID`. The reader skipped it, and everything on that network lost its fluid: the test world's "18 right" buffer read 0 % while it held 359.5 m³ (90 %). `FluidsOfPipeNetworks` now reads a missing id as 0. The test world is now a fixture, `Fixtures/PipeTestWorld.sav` in `SatisfactoryLedger.World.SaveFile.Tests` (the save of 2026-12-07 13:59, with "10 max"), and `A_fluid_buffer_on_the_pipe_network_numbered_0_holds_its_fluid` covers the fix: it fails on the reader before `c5243c8`. The same rule explains a fluid freight platform's mode: `mIsInLoadMode` is written only when the platform unloads.

**The byproduct VIP check (#131):** at each pipe junction, the arms that each lead to exactly one source of the network's fluid, and the height each arm's pipe comes in at (`EndBeside`). Where a secondary output comes in higher than another source, the check hits *so it comes last*; level (within 0.5 m), *so it shares evenly*, as amended on #130 (2026-12-03). With the generators at 100 % (30 of the 35 m³/min taken, 15 each when shared), the level build's Plastic refinery (25) backed up and the Alternate: Heavy Oil Residue refinery (10) didn't, as sharing predicts; with Plastic at 50 % (5) on 12-03, Alt backed up instead, which "comes last" can't explain. The owner swapped the two pipes between the junction's straight-through and welded-on ports, and nothing changed: the port doesn't decide. Read the buffer of the refinery that isn't backed up: a backed-up one stops and restarts, so its buffer swings (Plastic's between 1 and 48). On the main world it hits 4 junctions, a Quantum Encoder's Dark Matter Residue level with a Converter's.

## Technical choices to overrule

- **No test project.** The probe is a measuring tool for one decision. The checks get written test-first when the spec moves them into the World module, and the probe's code is a draft for that. The "today = app" check above is its one cross-check.
- **Where the probe has to interpret the ticket**, each is printed beside the count so it can be judged:
  - **Rule 23**, a branch "leaves" a junction when its side reaches no fluid output. It "has a valve" when one comes before the next junction or buffer. The limit half compares the branches' `mUserFlowLimit` with what the network's outputs put in. That only applies when every branch has a limit, and no valve in the owner's save has one. The save stores a limit **per second**: 50 m³/min typed in the game is 0.833, as the test world (#131) showed, so the probe multiplies by 60. The snapshot still keeps it as stored; the spec converts it at the save reader.
  - **Junctions at different heights**, each branch's highest point up to the next junction or buffer, counted at gaps of 1, 8 and 10 m.
  - **Rules 24 + 32**, "exactly one feeding pipe" became "a Mk.2 piece every path from the outputs to the inputs passes, in a network without a cycle, fed 600 m³/min or more, with two or more inputs". With one output, that is its own pipe. Gas networks are left out, as the map rules gases out.
  - **Rule 17** takes the reach at the max head lift, with the other buffers as full as the save says.
  - **Short networks** are those whose outputs, at their clock speeds, put in less than their inputs take. The height gap is between the inputs' pipe ends.
- **Rule 18 uses each buffer's fill from the save.** The parking note thought it wasn't read, but the save reader already reads a buffer's fluid into `Stock`. The buffer's capacity comes from the Catalog (`StorageDocument`), not from the save, which has no capacity of its own.
- **The 12 m max lift applies to every fluid output, extractors too.** #104 says "12 m for machines". Today BR-A22 gives machines and extractors the same 10 m, so the probe keeps them together. That's for the owner to confirm.
- **"After the move" changes only what was decided:** the max head lift (rule 10) and the buffer lift (rule 18). Valves stay two-way, as BR-A22 has them. An unpowered pump lifts 0 m only in rule 6's comparison.
- **Rates are `double`, not `Rate`.** `CODING_STANDARDS.md` keeps rates exact in the domain (ADR-0004). The probe only compares sums against thresholds, so it reads the recipe amounts as `double`. The spec's checks use `Rate`.

## Review

`/code-review` on PR #127. The spec reviewer found three counts #105 asks for missing or partial, and those are in now. It also found the "after" scenario changing more than #104 decided, so that's back to rules 10 and 18 only. Rule 24 + 32 couldn't take an output's own pipe as the trunk, and rule 7 used a different idea of a gas network than the head-lift checks. Both are fixed, and `mMaxPressure` is now read from the Docs file. Left as they are: rule 6's hits are pumps, with the pipes lost as a count beside them, and rule 17 uses the max head lift. Both are named above for the owner. The standards reviewer's smells (rule numbers as text, three parameters travelling together through the head-lift rules) are left: they're the probe's, and the spec's code is written anew.

## Design

- **The module that owns the concept:** the World module, when the spec moves the checks in. Today the head lift is `World.Domain.Pipes.HeadLift` plus `World.Map.PipeHeadLifts`. The probe changes neither interface. It reads `SnapshotDocument` and copies `HeadLift.Reaches` into `PipeReach`, with the scenario's changes as parameters.
- **The deletion test:** deleting the probe loses only the counts in issue #105's resolution comment. Nothing in the app calls it, and the CI only builds it. `PipeWorld` is the one deep piece: one class hides how a snapshot spreads a pipe network over buildables, connections and links. The spec's design-risk module will want the same thing, and this is a draft of it.
- **`PipeReach` beside `HeadLift.Reaches`:** a duplicate on purpose, so the probe could try variants without touching the app's numbers. The spec decides which variant `HeadLift` takes, and then this copy goes.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`field` in a property (C# 14):** `public IReadOnlySet<string> Fed => field ??= …;` declares the property's backing field without naming it. `field` is that hidden field, so this computes once, on first read. | Java has no properties: a private field plus a getter that checks `if (fed == null)`, or Lombok's `@Getter(lazy = true)`. Kotlin's `by lazy` is closest. |
| **`InternalsVisibleTo` for a tool:** a friend assembly sees every `internal` type, not a chosen few. The eval tool's architecture test (`EvalToolTests`) names the namespaces it may reach; the probe has no such test yet. | Java's module system can `opens`/`exports … to` a named module per package, which is finer grained than this per-assembly grant. |
| **`using (FileStream file = …) { … }`:** the block form disposes the file at the closing brace, so the save is closed before the long work starts. `using var` would hold it until `Main` returns. | try-with-resources: `try (var file = new FileInputStream(…)) { … }`. |
| **`FormattableString.Invariant($"…{x:0.0}")`:** formats an interpolated string with the invariant culture, so `45.1` doesn't print as `45,1` on a Dutch Windows. Plain `$"…"` uses the current culture. | `String.format(Locale.ROOT, "%.1f", x)`. |
