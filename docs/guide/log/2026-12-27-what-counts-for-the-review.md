# Only features and fixes count for the architecture review

**Kind:** other

A tooling step. The architecture review was due after ten step logs of any kind, so reviews, retros and tooling brought the next review closer. The owner decided that only a significant change to the code counts: a feature or a bug fix.

- **The step log says its kind:** `feature`, `fix` or `other`, in one line under the title (`.claude/skills/step-log/SKILL.md`). Every step still writes a log.
- **The SessionStart hook** (`.claude/hooks/session-start.ps1`) counts the logs whose line says `feature` or `fix`. Tried with nine and with ten such logs: silent, then due.
- **The next review still reads the *Shortcuts* of every log**, so what a refactor left open isn't lost.

**Technical choices to overrule:**

- Each ticket of a spec that adds something for the user counts as one feature, so a large spec can make a review due by itself.
- The older logs get no kind, so they count for nothing. The review that follows this step covers them.
