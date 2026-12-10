---
name: apphost
description: Start, stop or check the AppHost (the app, its API and the Aspire dashboard) through one script. Use whenever the owner asks to start, restart or stop the AppHost, or a step needs it running.
---

Run with the PowerShell tool, from the checkout whose AppHost should run (the repo or a worktree):

```powershell
powershell -NoProfile -File scripts/agent/apphost.ps1 start | stop | status
```

- **Never** `dotnet run --project src/SatisfactoryLedger.AppHost` as a background command: Claude Code stops its own background commands when memory runs low, and the AppHost goes with them. The script starts it through WMI, outside this session, so it stays up.
- `start` waits for the app and prints the branch, the app (http://localhost:4200), the dashboard's login link and the log's path; give the owner the app and the dashboard link. When one is running already it says so; to run another checkout's, `stop` from the one running first.
- `stop` ends the AppHost and its services; the containers keep running for the next start.
- When `start` fails, it prints the log's tail; the whole log is `.git/apphost.log` of that checkout.
