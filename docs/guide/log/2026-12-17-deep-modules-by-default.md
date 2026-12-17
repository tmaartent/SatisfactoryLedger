# 2026-12-17 · Deep modules by default

Workflow and standards only, asked for by the owner. A feature kept landing as shallow modules, deepened later by a separate run (the 2026-12-16 review's cards, PR #353). The plugin's skills slice a spec into vertical tickets that implementers build side by side, and nothing names the module a feature deepens before the tickets are cut.

- **`CLAUDE.md`, a new *Deep modules* section that wins over the plugin's skills:**
  - a spec names, for each concept, the module that owns it, its interface and what that hides;
  - the tickets that extend one module form a chain;
  - a spec's last ticket deepens what the spec touched.
- **`CODING_STANDARDS.md`, *Modules*:** two rules taken from #353, *Callers only copy* and *One shape per concept*.
- **`spec-run`:** tickets that extend the same module go to one implementer, as tickets that edit the same large files already did.

## Technical choices to overrule

- **Chained tickets per module** trade concurrency in a run for one owner of a module at a time.
- **No automated check of depth.** A ratchet on public types (an architecture test against a committed list) waits until these rules have been tried.
