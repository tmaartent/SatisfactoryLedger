# Triage Labels

The skills speak in terms of five canonical triage roles. This file maps those roles to the actual label strings used in this repo's issue tracker.

| Label in mattpocock/skills | Label in our tracker | Meaning                                  |
| -------------------------- | -------------------- | ---------------------------------------- |
| `needs-triage`             | `needs-triage`       | Maintainer needs to evaluate this issue  |
| `needs-info`               | `needs-info`         | Waiting on reporter for more information |
| `ready-for-agent`          | `ready-for-agent`    | Fully specified, ready for an AFK agent  |
| `ready-for-human`          | `ready-for-human`    | Requires human implementation            |
| `wontfix`                  | `wontfix`            | Will not be actioned                     |
| –                          | `in-progress`        | A session has a branch for it            |

`in-progress` is this repo's own: `scripts/agent/worktree-setup.sh` sets it on the issue a `<kind>/<n>-<slug>` branch names, and merging the PR closes the issue. The SessionStart hook lists an issue as *in progress elsewhere*, not as ready to start, when it has this label, a branch on GitHub named `<kind>/<n>-…`, or an open PR that closes it.

When a skill mentions a role (e.g. "apply the AFK-ready triage label"), use the corresponding label string from this table.

Edit the "Label in our tracker" column to match whatever vocabulary you actually use.
