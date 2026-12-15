# 2026-12-16 · A spec claimed by its integration branch, and a finished spec flagged for closing

Tooling only, two follow-ups of the in-progress claim (#317).

- **Skill `spec-run`:** the integration branch is named `feat/<spec>-<slug>`, so a pushed integration branch makes the session-start note list the spec as in progress for every other session, from the first push rather than from the draft PR.
- **The session-start hook** lists a `ready-for-agent` spec whose sub-issues (its tickets) are all closed under *Specs whose tickets are all closed (propose closing them, not starting them)*, not as ready to start. #121 sat there after #258 and #268 had done both its tickets, since no PR closed the spec itself. Checked on mock specs: 2 of 2 closed is listed; 1 of 4 and a spec without tickets are not.

## Technical choices to overrule

- **Flagged, not closed:** the hook only reads; closing a spec stays a decision a session proposes and the owner confirms.
- **Tickets are read as GitHub sub-issues** (`subIssuesSummary`), not from the **Parent** line in a ticket's text; every spec from `/to-tickets` has them linked.
