# One Ollama volume for every checkout

A tooling step: the AppHost's Ollama keeps its models in one named volume, `satisfactory-ledger-ollama`, shared by every checkout and worktree, instead of a volume per checkout.

## Why

`WithDataVolume()` without a name makes `satisfactoryledger.apphost-<hash>-ollama-ollama`, the hash from the AppHost project's path. Every worktree that ever ran the AppHost made its own and pulled `qwen2.5:7b` into it again: five copies of 4.7 GB were on the owner's laptop. A model is only read once it's pulled, so one copy serves them all.

## How

- `AppHost.cs`: `.WithDataVolume(ollamaModelsSharedByEveryCheckout)`.
- The eval runner (ADR-0035) used to search Docker's volumes for the AppHost's by that name pattern, and stopped when it found none or several. It now uses the shared name by default (`RunOptions.Volume`); `--volume` still names another. When the volume is new, the runner pulls the model into it, as it already did for an empty one.
- **PostgreSQL keeps its volume per checkout:** two PostgreSQL containers on one data directory at once can corrupt it, and a worktree's test imports don't belong in the owner's database.

## .NET points worth noticing

- **Aspire's volume names:** `WithDataVolume()` names a volume `<app name>-<hash of the AppHost's path>-<resource>-<suffix>`, so one checkout keeps its data across restarts and branch switches, and two checkouts never share by accident. A name passed in is used as it is, like a named volume in a Docker Compose file against Compose's project-prefixed default.

## Design

No module of the app changes: the AppHost's composition and the eval tool. The name is written twice, in `AppHost.cs` and `RunOptions.cs`: the tool doesn't reference the AppHost project, and the two live in one repo.

## Technical choices to overrule

- **Only Ollama shared**, not PostgreSQL (above).
- **The volume search removed** from the eval runner rather than kept for the old names: the old volumes go once this is merged. A side effect: a mistyped `--volume` no longer fails but makes a new, empty volume and pulls the model into it.
- **The name written twice** (`AppHost.cs`, `RunOptions.cs`), not shared through a project both reference: changed in one place only, the runner would pull the model into a volume of its own, costly but not wrong.
