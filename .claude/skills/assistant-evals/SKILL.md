---
name: assistant-evals
description: Running the Assistant's eval set (ADR-0035), or grading a committed run anew. Use when changing the Assistant's prompts, tools, model or the evals' checks.
---

The eval set needs Docker with the GPU and the AppHost's Ollama volume.

```bash
# The whole set; --case runs one case and writes a trial to the git-ignored trials/
dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- [--case <name>] [--baseline]
# After a change to the checks only: grade a committed run anew, without the model
dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- --regrade evals/explain-a-finding/runs/<run>.json [--baseline]
```
