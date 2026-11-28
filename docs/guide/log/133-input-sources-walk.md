# Step 133 · The input-source walk without copying the path, and a memory of what it found

Card F of the architecture review of 2026-11-28 (`docs/architecture/reviews/2026-11-28.md`), spec #91. The profile of 2026-11-28 found 97.6 % of a factory's handovers in one walk: following each input of each factory back upstream to its **input sources**. It copied the path at every step (61 % of the time), and walked every shared line again for every input and every item on it (576,900 walks for 30,850 distinct buildable and item pairs). The owner decided on both changes, with the cache per handovers computation, and the move to the snapshot only if the handovers stayed above 0.5 s. They didn't. Branch `perf/input-sources-walk`.

## Measured

As step 130 did: curl against the running AppHost from the main checkout, world "Desert Start Cleaned" (72 factories, snapshot `01a21822-…`), `GET /internal/world/arrangements/{run}/problem` for the whole world with default settings. A temporary `Stopwatch` around each factory's `SnapshotHandovers.Of(...).Inputs` in `WorldArrangement.Make` added up the handovers, a second one timed all of `Make`; neither was committed. One run was made for it (`01a223ee-80a1-79ce-9b52-378f42aa108d`); once the analysis service had fetched its problem, that process was stopped so the API was idle. One warm-up call, then three counted. The "before" row ran the domain files of `f03c8b7` with the same stopwatch, the "after" row the branch's `690f7e7`. Afterwards the run was deleted (DELETE 204, GET 404), the AppHost stopped and its containers stopped.

| Code | Handovers (s) | All of `Make` (s) | curl, with loading the snapshot (s) |
|---|---|---|---|
| Before, `f03c8b7` | 3.63, 3.63, 3.61 | 4.77, 4.69, 4.73 | 5.42, 5.34, 5.51 |
| After, `690f7e7` | 0.35, 0.20, 0.27 | 1.65, 1.30, 1.38 | 2.96, 1.93, 1.97 |

About 3.3 s less in the handovers, and a problem made in under two seconds. The problem JSON (189,894 bytes) was **byte-identical** before and after. The handovers are under the owner's 0.5 s, so the cache stays where it is.

The profile's prototypes predicted it: 1.5–1.6 s with change 1 alone, 0.2–0.3 s with both. The prototype kept its memo for a whole `Make`, across factories; this one lives per factory's handovers and gets the same figures, so the repeats were within a factory (Radio Control Systems' 64 inputs over one manifold) more than between them.

## Design

- **Module:** `InputSources` (`World.Domain`), the walk behind the input sources of a factory's handovers. `FactoryHandovers.IncomingOf` makes one for all of a factory's inputs.
- **Interface changes:**
  - `FactoryHandovers.Of`, the handovers' interface, doesn't change (the spec's decision). Neither do `SnapshotHandovers` or their two callers.
  - `InputSources` was a static class with one `Of`. It's now a class with a primary constructor `(WorldGraph world, FlowReadings readings)` and an instance `Of(to, item, perMinute)` that remembers what earlier calls found. The static `Of(world, to, item, perMinute, readings)` stays, as one walk on a fresh instance: `BlockageTrace` and `InputSourcesTests` call it and didn't change. That's a wider interface than before, flagged for the owner.
- **The cache rule**, written on the `remembered` field: a (buildable, item) result is stored only when its walk met no buildable already on the path, here or anywhere upstream. Nothing upstream of such a buildable lies on a path to it, since a loop through it would have met the path, so it's the same answer whichever way the walk came. A result cut short by a loop is never stored. Stored parts are only read; `Of` copies them into the amounts it returns.
- **Deletion test:** delete the cache and the handovers go back to 1.5 s (the profile's change 1 alone); delete the backtracking and they go back to copying a path some 48 deep at every step. Both earn their keep. The instance form of `InputSources` exists only to hold the cache and the path: delete it, and there is nowhere to keep either across a factory's inputs.
- **Glossary:** none. **Input sources** is already the term; the cache is no domain concept.

## How it was built

`tdd` at the seam the spec agreed, `FactoryHandoversTests`, through the handovers' public `Of`:

1. **The characterisation tests, green before any change** (`test(world):`):
   - `A_loop_upstream_of_its_inputs_is_followed_once_from_each_input`: two smelters feed a loop with two splitters, and two of our constructors each take off it at a different splitter. Each input's walk stops where it comes back to its own path, so the two see different shares (31 from the other factory's smelter and 29 from the one of no factory, worked out by hand). A cache that ignored the rule fails it: with the rule switched off, it reported 36 and 24.
   - `Inputs_sharing_one_line_upstream_get_the_same_sources_as_each_alone`: two constructors on one split line, together and each alone.
2. **Change 1** (`perf(world):`): one `HashSet` for the path; a buildable adds itself before going upstream and removes itself in a `finally`. The lazy `Where` checked each upstream buildable when the loop got to it, after the sibling before had taken itself off again, so it saw the same path the copy had.
3. **Change 2** (`perf(world):`): the local function became the instance's `Fractions` (look up, or walk and store when the rule allows) and `Walk` (one step upstream, which also reports whether it met the path). The check against the path moved from the `Where` into the loop body, because that's where a skip is noticed.

Guards, green after each change without editing a test: `World.Domain.Tests` (423), `World.Simulation.Tests` (62, the stored analyses unchanged, no `REGENERATE_ANALYSIS_FIXTURES`), and the whole solution.

**Test run:** `dotnet build SatisfactoryLedger.slnx` 0 warnings, 0 errors; `dotnet test SatisfactoryLedger.slnx` 1375 passed, 0 failed (integration tests included, Docker running); no stored analysis changed.

## .NET points

| Here | In Java / TypeScript |
|---|---|
| **Deferred LINQ and a set that changes in the loop**: in change 1, `foreach (… in world.Upstream(at).Select(…).Distinct().Where(from => !passed.Contains(from)))` asks `Where` for one element at a time, so `passed` is read as it is at that moment. Primer: *.NET basics → A LINQ filter runs as the loop reaches each element*. | A Java stream is lazy too, but its *non-interference* rule says not to change what a lambda reads mid-stream; TypeScript's `filter` is eager and would check against the set as it was. |
| **`try`/`finally` to undo a step of a walk**: `passed.Add(at); try { … } finally { passed.Remove(at); }`. The same as Java; `finally` runs on an exception too, so a walk that throws leaves the set as it found it. | Identical in Java and TypeScript. |
| **A primary constructor on a class whose methods use its parameters**: `sealed class InputSources(WorldGraph world, FlowReadings readings)`. The compiler keeps them in hidden, non-`readonly` fields. Primer: *.NET basics → A primary-constructor parameter used in a method is a hidden field*. | Java has no primary constructors on classes: you'd write the two `private final` fields and the constructor. |
| **A named value tuple as the result and as a dictionary key**: `(Dictionary<BuildableId, double> Parts, bool MetPath) Fractions(…)`, deconstructed with `(Dictionary<BuildableId, double> parts, bool metPath) = Walk(at, item);`, and `Dictionary<(BuildableId At, ItemId Item), …>`. Primer: *Value tuples*, *A value tuple as a dictionary key*. | Java needs a `record` for both, or a `Map.Entry`; TypeScript returns `[parts, metPath]` and keys a `Map` by a string. |
| **A static and an instance method of the same name**: `InputSources.Of(world, to, item, perMinute, readings)` and `inputSources.Of(to, item, perMinute)` are overloads; the static one makes a fresh instance and calls the other. | Java allows the same, as long as the parameter lists differ. |

## Choices to overrule

- **`InputSources` became an instance class**, with the static `Of` kept for `BlockageTrace` and `InputSourcesTests`, rather than a separate type for the cache or a cache parameter on the static `Of`. One type keeps the walk and what it remembers together.
- **The cache rule is the cautious one:** any buildable met on the path anywhere upstream keeps a result out of the cache, even a loop that lies wholly upstream of it. A finer rule could store those too; in the owner's world no input line has a loop at all (the profile counted none), so it would save nothing measurable.
- **`BlockageTrace` still walks with a fresh instance per call**, as before. It wasn't measured and isn't in the spec.
- **The "before" numbers are taken again on `f03c8b7`** with the same simple stopwatch, not the profile's 3.50 s, which had nested stopwatches inside the walk. Both say the same: about 3.5–3.6 s.

**Files:** `src/Modules/World/SatisfactoryLedger.World.Domain/InputSources.cs`, `FactoryHandovers.cs` (`IncomingOf`); `tests/SatisfactoryLedger.World.Domain.Tests/FactoryHandoversTests.cs`; `docs/guide/primer.md`; `docs/architecture/reviews/2026-11-28.md` (card F's Status line); this log.

## Review fixes

From the two-axis review of PR #93; behaviour unchanged:

- **The instance interface is internal.** `InputSources`' constructor and instance `Of` are `internal`: only `FactoryHandovers`, in the same assembly, keeps one. The static `Of` stays public for the blockage trace and the tests. That takes back the widening the step had flagged.
- **Its fields are `readonly`.** The primary constructor became an ordinary one with two `private readonly` fields, as this step's own primer entry advises for a class that keeps state: a primary-constructor parameter can't be `readonly`, and an internal constructor can't be written as a primary one either.
- **One name per concept.** `Fractions` and `Walk` became `PartsOf` (looks up the cache, or walks) and `WalkFrom` (walks), and the `(Parts, MetPath)` tuple a private `record struct Walked`.
- **No doc written twice.** The static `Of`'s `readings` parameter inherits the constructor's text (`<inheritdoc path=...>`), and the instance `Of` points to the static one.

| .NET / C# | Java / Spring |
|---|---|
| **A primary constructor is always as visible as the class's default** and its parameters are mutable captures; for an `internal` constructor or `readonly` state you write the constructor out. | Java records' canonical constructor can't be narrowed either; a plain class with `private final` fields is the usual answer. |
| **`<inheritdoc cref=... path=...>`** copies one part of another member's XML doc. | Javadoc's `{@inheritDoc}`, which only works for overrides; C#'s works for any member. |
