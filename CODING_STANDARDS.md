# Coding standards

The judgement calls a review checks in this repo. The build already enforces one type per file (StyleCop SA1402, SA1649) and the module dependencies (`tests/SatisfactoryLedger.ArchitectureTests`), so they aren't repeated here.

**No comments in the code** (ADR-0036): names, types and tests say what it does, and a comment stays behind when its code moves. The architecture tests and the web lint fail on one; only directives (`#pragma warning`, `<inheritdoc/>`, `eslint-disable…`, `@ts-expect-error`) stay, with no text after them.

Structure is described in the vocabulary of the `codebase-design` skill: **module**, **interface**, **implementation**, **depth**, **seam**, **adapter**, **leverage**, **locality**. Domain words come from `GLOSSARY.md`.

## Modules

- **Every member in `src/` has a caller in `src/`, or in a tool in `tools/`** (decided 2026-11-28: the eval tool's `ExplanationPrompt.FingerprintOf`, ADR-0035). Logic lives in the module that owns the concept, which production calls and tests test; a helper added to another module just to have something to assert on is a finding. Example: `DronePort.EnergyOf` and `Generator.BurnRate`, `SupplementalRate`, `ByproductRate` in the Catalog, used only by tests while the World module computed the real rates.
- **The second copy moves home.** A calculation of a concept that a module already derives, written again next to its caller, is a finding: the caller asks the module, and the module's interface widens if it can't answer yet. Search for the concept by its glossary term and its code names. Example: "oldest factory" decided both by a sort in `MachineMatch` and by a comparison in `SnapshotFactories` (step 122).
- **Callers stay on the interface.** A caller that reaches past a module's interface into its implementation is a finding.
- **Callers only copy.** An endpoint, answer or page that looks up, counts or formats what a module could return is a finding: the module returns it. Example: the rail answers looked kind texts up and counted them until the rails result stored both (#347); the map page now only places the modules (#348).
- **One shape per concept.** Near-identical types for sibling kinds are a finding: one type takes both. Example: the twin rail risk kind rows and reports, now `RailRiskKindRow<TOrder>` and `RailRiskReport<TKind,TRisk>` (#346).
- **The interface is the one agreed.** A module interface wider than the spec or ticket agreed is flagged, so the owner can accept it or rework it.
- **Seams follow `codebase-design`:** one adapter means a hypothetical seam, two adapters a real one (see its `DEEPENING.md`).

## Domain

- **Rates are exact rationals** (`Rate`), never `double` or `decimal` (ADR-0004).
- **Names come from `GLOSSARY.md`.** A type, member, test or route named outside it is a finding, and so are "manager", "helper" and "util": a domain service is named after what it does.
- **A rule changed in code is changed in the docs:** the business rule in `docs/domain/business-rules.md`, the term in `GLOSSARY.md`, the ADR when a decision changes.
- **A case the ticket's rule doesn't hold for** is flagged, even when the step log calls it narrow: the owner decides the domain.
- **The model is not the game.** Docs, step logs, UI text and replies say what happens *in the model*; a model result stated as what happens in the owner's game is a finding.
- **Items and buildings go by their in-game display names** (Ficsite Trigon, not "ficsite mesh"), as the Docs file fixture names them.

## Persistence

- **A transaction you open yourself runs inside the execution strategy, so a retry repeats all of it.** Aspire's Npgsql retries a command that fails for a passing reason, and refuses a `BeginTransactionAsync` it didn't start: the whole transaction goes inside `db.Database.CreateExecutionStrategy().ExecuteAsync(…)`, as `ImportMapArtHandler` does. Where a library opens the transaction (Wolverine's outbox), that `DbContext` has retries off instead (`WorldModule`). A transaction opened around the strategy is a finding.

## Messages

- **A state change starts from the state it expects.** An endpoint or handler that moves a record from one state to another (a run from pending to ready) checks the record is still in that state, and answers any other state as already done: messages arrive late, twice, or after a restart. Example: the late proposal that turned a run failed as *interrupted twice* back into a ready one (spec #319's review).

## Commits

- **One feature per commit.** Unrelated changes go into separate commits, even when they touch the same files.
- **A refactor changes no behaviour.** A behaviour change agreed for a refactor goes into its own `fix:` or `feat:` commit, before the `refactor:` one, and builds on its own. Example: step 124's 4-pixel press on the belt floor, which first sat inside the refactor.

## Tests

- **One behaviour per test, named in domain language**, not after how a collection or method behaves.
- **Replace, don't layer:** when a deepened module's interface has its own tests, the old tests of the shallow modules it replaced are deleted, unless the owner keeps them as a safety net.
- **End-to-end tests are few**, and say they're end-to-end.
- **Ages in a test are fixed.** A test whose outcome hangs on which factory, snapshot or run is oldest gives them fixed ids (`019ac000-0000-7000-8000-00000000000N`, as `SnapshotFactoriesTests` does), never `Guid.CreateVersion7()`: two made in the same millisecond sort at random. Example: the first `TraceAll` test of step 125, green half the time.
- **A type assertion left in the web code is only for a stand-in.** The lint rule bans `as`; an `eslint-disable-next-line` for it is only for a stand-in for something jsdom or Angular can't make (a canvas context, a `TemplateRef`), named so it says so, with no reason after `--` (ADR-0036). Any other is a finding: annotate, use `satisfies`, `querySelector<T>()` or `instanceof`, or give the test data every field.
