# A script that starts the AppHost

A tooling step: `scripts/agent/apphost.ps1 start | stop | status` runs the AppHost of the checkout it is called in, so the owner can ask Claude to start it and have it stay up.

## Why

Started as a background command of Claude Code, the AppHost was stopped three times in one morning: Claude Code stops its own background commands when memory runs low, and on this 16 GB laptop the AppHost, Docker's VM and a browser are enough for that. A process Claude Code didn't start, it leaves alone.

## How

- **Started through WMI** (`Win32_Process.Create`), so the AppHost's parent is Windows' WMI service, not Claude Code's shell, and no job or process tree ties it to the session. Windows then handles low memory as for any other program, by paging.
- **Hidden**, with its output in `.git/apphost.log` of the checkout; the pid of the `cmd` that runs it goes in `.git/apphost.pid`. Each worktree has its own `.git` folder, so each has its own log and pid.
- **`start`** waits for the web app on port 4200 and prints the branch, the app, the dashboard's login link (from the log) and the log's path; it stops early, with the log's tail, when the AppHost dies while starting. When one is running already, it says so and prints the same.
- **`stop`** ends the tree from that `cmd` (`taskkill /T`). Aspire's orchestrator (`dcp`) runs detached from the AppHost by design and ends itself once the AppHost is gone. The containers (PostgreSQL, RabbitMQ, Ollama) keep running, and the next start uses them.

## .NET points worth noticing

- **Aspire's DCP** is a separate program (`dcp.exe`, about a dozen processes per run: an API server, controllers and one monitor per service and container). It plays the part Docker Compose or a Kubernetes control plane would in Java land, started by the AppHost and watching it: a process tree kill doesn't reach it, and needn't.

## Design

No module of the app changes: the step adds `scripts/agent/apphost.ps1` and the `apphost` skill that runs it, so CLAUDE.md stays as it was. Deletion test: remove it and the AppHost goes back to dying with the session's background commands under memory pressure.

## Technical choices to overrule

- **PowerShell, not bash** like the other scripts: WMI's `Win32_Process.Create` and the process queries are native to it.
- **Port 4200 as "started"**: the web app is the last resource to come up; the API answering earlier says less.
