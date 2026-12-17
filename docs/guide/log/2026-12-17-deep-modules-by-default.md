# 2026-12-17 · Deep modules by default

Workflow and standards only, asked for by the owner. A feature kept landing as shallow modules, deepened later by a separate run (the 2026-12-16 review's cards, PR #353). The plugin's skills slice a spec into vertical tickets that implementers build side by side, and nothing names the module a feature deepens before the tickets are cut.

- **`CLAUDE.md`, a new *Deep modules* section that wins over the plugin's skills:**
  - a spec names, for each concept, the module that owns it, its interface and what that hides;
  - the tickets that extend one module form a chain;
  - a spec's last ticket deepens what the spec touched.
- **`CODING_STANDARDS.md`, *Modules*:** two rules taken from #353, *Callers only copy* and *One shape per concept*.
- **`step-log`, a *Shortcuts* section:** each place left shallow on purpose, with the deep version and why now. The spec's deepening ticket starts from them, and so does the architecture review for steps outside a spec. Not code comments (ADR-0036), not an issue each.
- **The code is the source of truth (`CLAUDE.md`, *Conventions*):** step logs, reviews and closed issues are history, and a fact about the code is checked in the code. A root `.ignore` keeps the step logs out of Grep and ripgrep, so a search for a concept finds the code and the documents kept current; a step reads a log by its path.
- **`spec-run`:** tickets that extend the same module go to one implementer, as tickets that edit the same large files already did.

## Technical choices to overrule

- **`.ignore`, not `.gitignore` or a search setting.** ripgrep (and so Claude Code's Grep) reads it; git doesn't. The owner's own `rg` skips the logs too, unless given `--no-ignore`.

- **Chained tickets per module** trade concurrency in a run for one owner of a module at a time.
- **No automated check of depth.** A ratchet on public types (an architecture test against a committed list) waits until these rules have been tried.
