---
name: step-log
description: The log every step writes for the owner, the primer of .NET quirks, and the architecture review every ten features and fixes. Use at the end of every step that changes the repo, before its last commit, and when summarising a step in the reply.
---

The owner is experienced with DDD, TDD, Java/Spring, Python, databases and unit testing, and new to .NET. Explain .NET by mapping it to the Java/Spring equivalent (see `docs/guide/from-java-spring.md`, and TypeScript where useful); don't re-explain DDD or TDD.

## The step log

`docs/guide/log/<YYYY-MM-DD>-<step>.md`, named by the day the step starts (the numbered logs are older steps), and summarised in the reply. Under its title stands one line, `**Kind:** feature`, `**Kind:** fix` or `**Kind:** other`:

- `feature`: the app or the MCP server does something new or different for its user. In a spec, each ticket that does so.
- `fix`: a bug in the app or the MCP server is gone.
- `other`: everything else, such as an optimisation, a refactor or review card, review findings, a retro, tooling, docs or tests.

The log holds:

- **What was built, how, and which files.**
- **The .NET / ASP.NET Core / C# points worth noticing**, each mapped to Java/Spring.
- **Design:** the module that owns the concept, whether its interface changes, and what the deletion test says about anything new.
- **Shortcuts:** each place left shallow on purpose: what, where, the deep version in the `codebase-design` vocabulary, and why now.
- **Technical choices to overrule:** every technical choice made with a sensible default, so the owner can overrule it. Domain matters aren't made here: the owner decides them, through `/grill-with-docs`.

A docs-only or test-only step gets a short log: what changed and why.

## The primer

Anything that surprises someone coming from Java or TypeScript, and every new term, goes into `docs/guide/primer.md`, pointing to exact file and section names.

## The architecture review

`/improve-codebase-architecture` runs every ten step logs of kind `feature` or `fix`, or sooner when one concept spreads over more than three files. Its cards go into `docs/architecture/reviews/<date>.md`; the step that does a card updates its **Status:** line (its step log, branch: GitHub links the branch to its PR).

- **Closing a review:** once every card is done or dropped, a `## Closed` section ends the review: the date, what the cards achieved, and *Carried to the next review*, every shortcut in the step logs since the review that is still open, each with its log.
- **The count:** step logs of kind `feature` or `fix` added since the newest review's commit, or since its `## Closed` commit once it has one (the SessionStart hook counts the same way).
- **The next review** starts from the *Shortcuts* of every step log since then, of any kind (`git log --diff-filter=A --name-only --format= <that commit>..HEAD -- docs/guide/log`), and from the carried list of the review before it.
