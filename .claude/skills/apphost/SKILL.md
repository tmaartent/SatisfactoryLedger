---
name: apphost
description: Start, stop, check or rebuild the AppHost (the app, its API and the Aspire dashboard) through one script. Use whenever the owner asks to start, restart or stop the AppHost, a step needs it running, or code changed while it runs.
---

Run with the PowerShell tool, from the checkout whose AppHost should run (the repo or a worktree):

```powershell
powershell -NoProfile -File scripts/agent/apphost.ps1 start | stop | status | build
```

- **Never** `dotnet run --project src/SatisfactoryLedger.AppHost` as a background command: Claude Code stops its own background commands when memory runs low, and the AppHost goes with them. The script starts it through WMI, outside this session, so it stays up.
- `start` waits for the app and prints the branch, the app (http://localhost:4200), the dashboard's login link and the log's path; give the owner the app and the dashboard link. When this checkout's is running already it says so; when another checkout's holds the ports it names that checkout and starts nothing: `stop` there first, with the owner's yes when it's theirs.
- **The running app is what was built last,** so bring it up to date before the owner looks or a script opens it, and tell the owner to refresh the page:
  - a change in `web/` only: `build` (about 10 s), with the AppHost running;
  - a change in .NET code or the API's contract, or another branch checked out: `stop`, then `start`. A `start` while it runs builds nothing, and the branch it prints is the checkout's, not the build's.
- When `build` fails, it prints the log's tail; the whole log is `.git/web-app-build.log`.
- `stop` ends this checkout's AppHost and its services, one started without the script too; the containers keep running for the next start.
- When `start` fails, it prints the log's tail; the whole log is `.git/apphost.log` of that checkout.
