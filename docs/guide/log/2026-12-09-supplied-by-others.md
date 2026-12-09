# 2026-12-09 · Supplied by others, worded as the glossary words it

Issue #123 (spec #121), the first change to go through #122's rule. `trace_downstream`'s description pointed the model at an `others` field that `ExplanationPrompt.ForTheModel` removes (code review of #119). It now words *supplied by others* as `GLOSSARY.md` does, as *taken by others* has since #115.

## What changed

- `src/SatisfactoryLedger.Mcp/Tools/TraceTools.cs`: *supplied by others* is "the consumers run at full speed, partly on what other producers send them", not "the consumers also take from other producers; 'others' says who and how much". The MCP answer still has `others` for other clients; only the description changed.
- `tests/SatisfactoryLedger.Mcp.Tests/TraceToolsTests.cs`: a test pins the wording and that the description names no `'others'`, beside the one for *taken by others*. Red first, then green.

## The eval run, judged

One run of every case against Qwen 2.5 7B on the GPU, `evals/explain-a-finding/runs/2026-12-09T14-30-49Z.json`. The description is in every downstream case's prompt, so 7 cases changed: *too few consumers*, *supplied by others*, *consumer starved*, *storage full*, *nowhere to go*, *no drone refuels here*, *test world: smelters*. A Claude Code session judged their 21 answers as step 149 did (faithful to the facts as the model reads them; a next step that deals with the cause in full) and wrote two proposals.

| Case | Faithful, before → now | Next step follows, before → now |
|---|---|---|
| too few consumers | 1 → **3** | 3 → 3 |
| supplied by others | 0 → 0 | 0 → 0 |
| consumer starved | 0 → 0 | 2 → 2 |
| storage full | 3 → 2 | 3 → 3 |
| nowhere to go | 3 → 3 | 2 → 3 |
| no drone refuels here | 3 → 3 | 3 → 3 |
| test world: smelters | 0 → 1 | 0 → 0 |
| **Pooled** | **10 → 12** (48% → 57%) | **13 → 14** (62% → 67%) |

`--verdict` on the run, against `2026-11-29T14-14-53Z.json`:

```
  cause: 86% to 86%, confirm 76% (fell, gives way to faithful)
  sentences: 100% to 95% (fell), confirm 100%
  faithful: 48% to 57% (rose)
  next step follows: 62% to 67% (rose)
Keep, on the judgements: faithful rose, next step follows didn't fall, and a check other than cause fell, but not again in the confirm run.
```

Kept, and written as the baseline with `--verdict --baseline`. Over all cases *cause* is 89%, below the old baseline's 91%: the drop is in cases whose prompt didn't change (Qwen's noise, step 139).

**What the gain is, honestly:** the case the change aimed at didn't move. Both *supplied by others* cases still read the cause backwards in 5 of 6 answers: the Constructor as the one that supplies, or the Smelter short of Iron Ingot. The rise comes from *too few consumers* (+2), which reads the same description, and *test world: smelters* (+1), with *storage full* −1. At 3 repeats one answer is 33 points of a case, so this is the rule working as decided (one answer more is enough), not evidence the wording helped. The proposals say what might: name the other producer in the facts, since `others` is left out for the model.

## Design

- **Owner:** `TraceTools` in the MCP module, whose description is the tool's interface to a model. Interface unchanged in shape; one sentence of it changed.
- Nothing new to delete.

## .NET points

None new: the description is an attribute argument built from string interpolation of constants (`TraceCauses`), which the primer already covers.

**Checks:** `scripts/agent/check.sh dotnet` passes, guardrails included.
