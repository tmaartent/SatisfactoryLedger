# Step 135 · An eval case with two starts

Issue #98, of spec #92 (ADR-0035). Step 134 dropped the only case whose finding had more than one start, the Turbofuel Packager (D3, issue #95), so nothing graded step 65's lessons: *one start picked out of several*, and *causes merged into one that no start says*. This step adds a predictable case with two starts, each with a cause of its own, and grades an answer to it per start. Branch `feat/eval-two-starts`, on `feat/eval-baseline`. No run is committed yet: that is #99's.

## Design

- **The module that owns it:** the eval tool, `tools/SatisfactoryLedger.Assistant.Evals`. Nothing in `src/` changes, nor what a player sees.
- **The case** (`Cases/PredictableCases.SeveralStarts`, one case, `"two starts"`): an Assembler (Reinforced Iron Plate) short of two inputs. One Constructor at full speed makes 20 Iron Plate a minute of the 30 it needs (*too few producers*), and its Screws come from a Storage Container with nothing on its way in (*unknown supply*), 40 of 60. Both are offered two thirds, so the analysis set by hand is one the solver could leave. The trace gives the two starts in that order, at the Constructor and at the Storage Container. `EvalCases.All` lists it after the one-start cases and before the advanced.
- **`SmallWorld.Starved` takes several inputs** (`params (string Item, double Share)[]`): the machine runs at the smallest share, and that item is its limiting item. The one-item overload stays.
- **The checks' interface doesn't change** (`ExplanationChecks.Grade(explanation, facts, words)`); what *names* and *cause* look at does. When the answer has a paragraph per start, start *i* is looked for in paragraph *i*: its item, the building where it starts, its cause. Before, each was looked for anywhere in the text, so an answer that told the first start twice, naming the second only in passing, passed. When the paragraphs don't match the starts, *sentences* fails on that, and *names* and *cause* look in the whole text as before, so each check still says what it sees. A one-start answer is graded as before.
- **ADR-0035** says both: the predictable cases include one with two starts, and with several starts *names* and *cause* look per paragraph.
- **Deletion test:**
  - Delete the case, and no case has several starts: step 65's two lessons go ungraded, as after D3.
  - Delete `PerStart`, and *names* and *cause* grade the whole text again: an answer that tells one start twice passes them. It is small, but the one place the checks pair a start with its text.
  - Delete the `params` overload of `Starved`, and the case writes its `MachineStateDocument` in full, the one place in the cases that would.
- **Seams (agreed in #92):** the checks, with fixed answers; the case through the real MCP server and the Assistant's explaining code, with a fixed chat client (`EvalCasesTests`, whose theories pick the new case up by its name).

## How it was built

1. **The case, red first.** `EvalCasesTests.A_predictable_case_traces_one_finding_to_two_starts_with_causes_of_their_own` failed: no predictable case had more than one start. `Every_cause_term_has_a_predictable_case_of_its_own` now counts the one-start cases only. Then the case and the `params` `Starved`. Green the first time, with the existing theories: the trace through the MCP server gives *too few producers* for Iron Plate and *unknown supply* for Screws, in that order, and no class name reaches the facts.
2. **The checks per start, red first.** Facts with the case's two starts, and three tests: a paragraph per start, each with its own names and cause, passes *names* and *cause*; an answer telling the Iron Plate start twice, with Screws and the Storage Container only in passing in the first paragraph, fails *names*; a first paragraph merging both causes and a second without its own fails *cause*. The last two failed against the whole-text checks, the first on the test's own glossary fixture (its "make too little" isn't "makes too little"; the fixture now has both). Then `PerStart`.

**Test run:** `dotnet build SatisfactoryLedger.slnx` 0 warnings, 0 errors; `dotnet test SatisfactoryLedger.slnx` passed, integration tests included (Docker running), 84 of them in `Assistant.Evals.Tests`. With no run committed, the guardrail passes and says so.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **`params` of named tuples** (`Starved(name, params (string Item, double Share)[] inputs)`), called as `.Starved("assembler", (IronPlate, 2.0 / 3), (Screws, 2.0 / 3))`. Primer: *.NET basics → `params` of named tuples*. | Varargs of a `record Input(String item, double share)`, with `new Input(…)` at each call; a rest parameter of `[string, number]` in TypeScript. |
| **`MinBy` deconstructed**: `(string limiting, double share) = inputs.MinBy(input => input.Share);` gives the element with the smallest share and unpacks it. | `Arrays.stream(inputs).min(comparingDouble(Input::share)).orElseThrow()`, then two getters. |
| **`Zip` into pairs** (`starts.Zip(paragraphs)`), and a conditional that yields either it or `starts.Select(start => (start, explanation))`: both are `IEnumerable<(JsonElement, string)>`, so the ternary needs no cast. | No `zip` in Java's streams (an index loop, or Guava's `Streams.zip`); lodash's `zip` in TypeScript. |
| **`2.0 / 3`**, not `2 / 3`: integer division gives 0, as in Java. | The same rule. |

## Choices to overrule

- **The two causes are *too few producers* and *unknown supply*:** upstream, on two inputs of one machine, so the starts are at different buildings (Constructor, Storage Container) and of different items. A downstream case with two starts, or two causes on one item, would be another case.
- **One case with several starts, not one per pair of causes:** step 65's lessons are about there being several, not about which.
- **The case is predictable but not counted among the one per cause term;** `EvalCasesTests` asserts there's exactly one such case, which a second would have to change.
- **Per start means per paragraph, in the trace's order,** as the Assistant asks for each start in its own call and joins the answers with a blank line. A model that tells the starts in the other order fails *names* and *cause*.
- **With a paragraph count other than the starts', *names* and *cause* fall back to the whole text** rather than fail too: *sentences* already fails, and a single fault then lowers one pass rate, not three.

**Files:** `tools/SatisfactoryLedger.Assistant.Evals/Cases/PredictableCases.cs`, `Cases/SmallWorld.cs`, `Cases/EvalCases.cs`, `Checks/ExplanationChecks.cs`; `tests/SatisfactoryLedger.Assistant.Evals.Tests/Cases/EvalCasesTests.cs`, `Checks/ExplanationChecksTests.cs`; `docs/adr/0035-an-eval-set-for-the-assistant.md`; `docs/guide/primer.md`; this log.
