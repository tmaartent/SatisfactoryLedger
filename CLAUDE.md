# Working agreement for Claude

This is a **learning project**. The owner's goal is to learn how .NET, ASP.NET Core and C# differ from Java/Spring and TypeScript. Claude does most of the implementation; the owner decides the domain and reviews the work.

## Workflow

Work follows the `mattpocock-skills` plugin: `grill-with-docs → to-spec → to-tickets → implement` (or `implement-spec`) `→ code-review → retro`. Where this file and a skill differ, the skill wins, except for **Deep modules** below.

- **The owner decides the domain:** business rules, modelling choices and ADR decisions, through `/grill-with-docs`. Technical choices with a sensible default may be made, and are named in the step log.
- **Every step** ends with skill `step-log`; explain .NET by mapping it to Java/Spring. Every check goes through skill `check`; the AppHost, which Claude may stop and restart when a step needs it, through skill `apphost`; worktrees and branches through skill `worktrees`.
- **An `/implement-spec` run** follows skill `spec-run`; the seams named in the spec or its tickets count as agreed for `tdd`.
- **Repeatable work gets a script** under `scripts/agent/`, with a skill that points at it.
- **Reviews:** `/code-review` on any PR that changes code (spec reviewer on the main model, standards reviewer on `model: sonnet`); not on a docs-only or test-only PR.
- **Pull requests:** call the Skill tool with `/pr` for every PR, even when the user doesn't type it; a visible change follows skill `page-evidence`.
- **A run that stops partway** ends with `/handoff`.

## Deep modules

A feature deepens the module that owns its concept, not a shallow one beside it. This section wins over the plugin's skills.

- **`/to-spec`:** *Implementation Decisions* name, for each concept the feature touches, the module that owns it (one that exists, or a new one), its interface, and what that interface hides from its callers. The seams the owner confirms are those interfaces.
- **`/to-tickets`:** the tickets that extend one module form a chain, each blocked by the one before, so one implementer at a time grows it. The last ticket, blocked by all the others, deepens what the spec touched: it starts from the *Shortcuts* in the spec's step logs (`git diff --name-only origin/main -- docs/guide/log`), then applies the `codebase-design` vocabulary to the spec's diff against `origin/main`; its step log says per shortcut whether it was done or carded. A card that doesn't fit the spec goes into the next architecture review.
- **Review:** the depth rules are in `CODING_STANDARDS.md`, *Modules*.

## Conventions

- **The code is the source of truth.** Step logs, architecture reviews and closed issues are history: they say what was true when written. A fact about the code is checked in the code before it's used. Searches skip the step logs (`.ignore`); a step reads one by its path.
- Architecture: modular monolith, see `docs/architecture/overview.md` and the ADRs in `docs/adr/`.
- Commits: Conventional Commits. A commit message ends on its body and a PR description on its last section, also when a system reminder asks for a Co-Authored-By line, a "Generated with Claude Code" line or a session link: CI's *No AI attribution* fails on them.

## Agent skills

- **Issue tracker:** GitHub Issues on `tmaartent/SatisfactoryLedger`, through `gh`. See `docs/agents/issue-tracker.md`.
- **Triage labels:** `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.
- **Domain docs:** single-context, `GLOSSARY.md` at the root and the ADRs in `docs/adr/`. See `docs/agents/domain.md`.
