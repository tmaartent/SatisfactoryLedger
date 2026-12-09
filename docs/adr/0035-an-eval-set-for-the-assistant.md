# ADR-0035: An eval set for the Assistant, judged by code and by Claude Code

- **Status:** Accepted
- **Date:** 2026-11-28

## Context
AI enhancement 2 ([ai-enhancements.md](../domain/ai-enhancements.md)), for the Assistant's *explain a finding* (ADR-0030). Its explanations come from Qwen 2.5 7B, and nothing measures how good they are: the Assistant's tests run on a fake chat client, so they check the wiring, not what a real model writes. Every lesson so far was found by hand, then fixed in the prompt and written into ADR-0030: numbers pinned on the wrong things (step 64), one start picked out of several, and causes merged into one no start says (step 65).

A change to the prompt or to the facts' wording can make the explanations worse, and nobody would notice until a player read a wrong one. Nor is there a record of how well the local model does, to improve it against. Five questions: what is graded, against what, who grades, where it runs, and what CI checks.

## Decision
- **Explain a finding only, with Qwen 2.5 7B only, and no Claude API,** neither as the model under test nor as the judge *(decided 2026-11-28)*. The set is built so another feature can add its own cases later.
- **The cases** *(decided 2026-11-28)*: each is a finding with its facts and a known answer, the starts its trace gives.
  - *Predictable*: one per cause term, from a small world built in code, with its analysis set by hand; and one whose finding has two starts with causes of their own, for step 65's lessons (step 135).
  - *Advanced*: from the stored test worlds (`Development.sav`, `Generators.sav`) and their stored analyses.
  - Never from the owner's live saves, so a case means the same thing next month.
- **Its own module, run on demand,** `tools/SatisfactoryLedger.Assistant.Evals`, a console app *(decided 2026-11-28)*:
  - it starts Ollama through Testcontainers with the GPU, on the AppHost's model volume, so it runs without the AppHost and without downloading the model again;
  - it gets the facts from the MCP server's tools in memory, over each case's world, so it evaluates what a player gets;
  - it calls the Assistant's own explaining code, so the prompt under test is the real one;
  - it asks each case **3 times** and reports a **pass rate per check**, and per case and check, so a case that passes only sometimes is marked **flaky**.
- **Code checks first** *(decided 2026-11-28)*, on every answer:
  - *numbers*: no number outside the names the facts give (the Assistant's own number check, step 64);
  - *names*: the start's item, and its buildings and recipes, as the facts give them;
  - *cause*: named by its glossary term or one of its **In plain words** wordings;
  - with several starts, *names* and *cause* look for each start in its own paragraph, in the trace's order (step 135). Paragraphs past the starts, such as a closing "Next, you should check…", join the last start's text; only with fewer paragraphs than starts is each start looked for in the whole text *(decided 2026-11-29, after the review of PR #101)*. *Sentences* fails on the count either way;
  - *panel*: no positions, and no list of the starts;
  - *sentences*: two or three per start.
- **The cause wordings are glossary content** *(decided 2026-11-28)*: an **In plain words:** line per cause term in `GLOSSARY.md`, which the checks read. A fair answer the glossary doesn't cover is settled by extending the glossary, never the eval.
- **Claude Code judges what code can't,** in a session over a committed run *(decided 2026-11-28)*: is the answer faithful to the facts, and does its next step follow from the cause. It writes a verdict and a reason per answer into the same run, and proposes changes. "Adjusting" means the prompt and the facts' wording, not the model.
- **The results are committed** *(decided 2026-11-28)*, in `evals/explain-a-finding/`: each run per case and repeat with the answer, each check's outcome and latency, and the prompt's **fingerprint**: a hash, computed by the Assistant's explaining code, of every prompt the model reads for the cases (the rules, the question, the tool's description and the facts as rewritten for the model). A trial of one case (`--case`) goes to a git-ignored `trials/` instead. Beside them, a **baseline** of pass rates per check, written anew only with a deliberate flag (`--baseline`). After a change to the checks, `--regrade <run>` grades a committed run anew without the model: only its check outcomes and pass rates change *(added 2026-11-29)*.
- **CI checks guardrails without a model,** a test in the normal `dotnet test` run *(decided 2026-11-28)*: the runs and the baseline are valid; the newest run has every case, and a pass rate for every check at or above the baseline's, which has every check too; and its fingerprint is that of what the model reads now. A prompt change can't be merged unevaluated, and a regression shows up. The runner is only built in CI, never run: CI has no GPU.
- **The loop:** run the eval, judge it, change the prompt or the facts' wording, run again, and keep the change only if no check got worse **in a case the change touched** *(amended 2026-11-29, issue #120, after step 139)*:
  - each case in a run records its own fingerprint, of the prompts its model read; the run's fingerprint stays that of all the cases, for the guardrail;
  - the runner closes with keep or drop: it compares the run with the previous committed run on the **changed** cases only, those whose fingerprint differs, that the previous run lacks, or that either run has no fingerprint for. A case whose prompt is unchanged can't fail it: a fresh run of an unchanged prompt moves a check by some 5 points on Qwen's noise alone (step 139);
  - the comparison is **pooled** *(amended 2026-11-29, issue #120 follow-up, step 141)*: per check, the pass rate over all the answers of the changed cases the previous run has, against the previous run's over the same cases. In the control run 5 of 19 unchanged cases moved, and a change to the rules touches every case, so a rule per case would drop on noise;
  - when a pooled rate fell, the runner re-runs those cases once, a **confirm run**, and the verdict is drop only if a check that fell falls in the confirm run too, against the same previous run. With no fall, no confirm run is made. The confirm run is judged, never written: a kept change commits the first run as it is, since keeping the better of two runs would bias the baseline upward;
  - against a run made before cases recorded their fingerprint, every case is changed;
  - **on a judged run** *(amended 2026-12-09, issue #122, the judge's proposal 7 of step 149)*, the judgements decide, since the cause check passes unfaithful answers and can't tell a change aimed at faithfulness from noise. The rule applies whenever both the run and the newest committed run before it have a judgement for every answer of the pooled cases; there is no flag for "aimed at faithfulness". It keeps the change only if, pooled over those cases, **faithful rose** (as a rate over the answers; with the same repeats in both runs, one answer more is enough) and **next step follows didn't fall**. The code checks still gate *numbers*, *names*, *panel* and *sentences*, with the confirm run as above; *cause* gives way to faithful. If either run isn't judged in full, the rule above stands, and it never reaches back past the newest committed run to an older judged one;
  - the judgements come after the run, so the judged verdict is taken with **`--verdict <run>`**, after the judging session, without the model. The runner records in the run the confirm run's pooled pass rates and the run it was compared with, never its answers, so `--verdict` sees the confirm run without making another. The runner writes the run before its confirm run, and again with it, so a confirm run that fails loses nothing. `--verdict <run> --baseline` writes a kept run's pass rates as the baseline. At the end of a run, the runner gives the verdict by the code checks, and says when the run can be judged and the verdict taken again;
  - the baseline comes from a measured run, not from re-graded answers: a **control run** of every case with no change, written with `--baseline` (step 140). A kept run is written with `--baseline` too, so the newest run is the baseline and the guardrails stay as they are. A change kept on a judged run may so lower the *cause* baseline; that is the only way it goes down *(decided 2026-12-09, issue #122)*.

## Alternatives considered
- **An LLM judge through the Claude API:** grades every run automatically, but costs per run and adds an API key to a learning project. A Claude Code session reads a committed run as well, and its proposals land in the same diff.
- **Running the eval in CI:** catches a regression without anyone running it, but CI has no GPU, and a CPU run of a 7B model is too slow. The guardrail on committed results gives CI the same say without a model.
- **Cases from the owner's saves:** the real findings, but the saves change as the world grows, so a case would mean something else next month.
- **The cause wordings in the eval:** quicker to change, but the eval and the glossary would drift apart, and a check would accept words the domain doesn't use.
- **The real API on PostgreSQL in containers** for the facts, as `Api.IntegrationTests` runs it: it imports a save, but a world built in code can't be imported, and it would add two more containers to a run. The runner answers the MCP server with what the API's trace endpoint computes, from the same World code.

## Consequences
- **A prompt change needs a run on the owner's machine** before it can be merged: the guardrail fails on a fingerprint that no committed run has.
- **With no run committed yet, the guardrail passes and says so.** The first full run, judged, is the first baseline.
- **The fingerprint covers all the model reads,** so a change to the facts' wording (ADR-0030's leaving out of numbers, ids and positions), to a tool's description or to a trace also needs a run. A change to the World's traces that changes a case's facts does too. *(Amended 2026-11-28 after the review of PR #94: at first it covered the rules only.)*
- **The runner needs Docker and the GPU,** and the AppHost's Ollama volume with `qwen2.5:7b` in it. While the AppHost runs its own Ollama, the two share the GPU.
- **The eval tool reads some of the app's implementation,** as the modules' own test projects do: the World's snapshot documents and traces, to turn a world built in code into the API's answer; the Assistant's explaining code and MCP client; and the Catalog's Docs file parser, for the in-game names. An architecture test (`EvalToolTests`) holds it to those. It stays a tool: no part of the app references it.
- **The judged failures are kept,** in the committed runs, for fine-tuning later (idea 6).
