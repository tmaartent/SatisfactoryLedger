# Working agreement for Claude

This is a **learning project**. The owner's goal is to learn how .NET, ASP.NET Core and C# differ from Java/Spring and TypeScript. Claude does most of the implementation; the owner decides the domain and reviews the work.

## Workflow

Work follows the `mattpocock-skills` plugin: `grill-with-docs → to-spec → to-tickets → implement` (or `implement-spec`) `→ code-review → retro`. Where this file and a skill differ, the skill wins.

- **The owner decides the domain:** business rules, modelling choices and ADR decisions, through `/grill-with-docs`. Technical choices with a sensible default may be made, and are named in the step log.
- **Every step** ends with skill `step-log`; explain .NET by mapping it to Java/Spring. Every check goes through skill `check`; the AppHost, which Claude may stop and restart when a step needs it, through skill `apphost`; worktrees and branches through skill `worktrees`.
- **An `/implement-spec` run** follows skill `spec-run`; the seams named in the spec or its tickets count as agreed for `tdd`.
- **Repeatable work gets a script** under `scripts/agent/`, with a skill that points at it.
- **Reviews:** `/code-review` on any PR that changes code (spec reviewer on the main model, standards reviewer on `model: sonnet`); not on a docs-only or test-only PR.
- **Pull requests:** call the Skill tool with `/pr` for every PR, even when the user doesn't type it; a visible change follows skill `page-evidence`.
- **A run that stops partway** ends with `/handoff`.

## Conventions

- Architecture: modular monolith, see `docs/architecture/overview.md` and the ADRs in `docs/adr/`.
- Commits: Conventional Commits, no AI co-author lines. Pull requests: no AI attribution in the description (no "Generated with Claude Code" line, no Claude session link).

## Agent skills

- **Issue tracker:** GitHub Issues on `tmaartent/SatisfactoryLedger`, through `gh`. See `docs/agents/issue-tracker.md`.
- **Triage labels:** `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.
- **Domain docs:** single-context, `GLOSSARY.md` at the root and the ADRs in `docs/adr/`. See `docs/agents/domain.md`.
