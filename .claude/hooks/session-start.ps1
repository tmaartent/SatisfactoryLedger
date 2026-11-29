# SessionStart hook: where the work stands, so a fresh session (after /clear) picks up from GitHub instead of memory.
# Prints plain text; Claude Code adds a SessionStart hook's output to the session's context. It stays silent when gh
# can't reach GitHub, so a session never fails to start because of it.
$ErrorActionPreference = 'Stop'
try {
    $since = (Get-Date).ToUniversalTime().AddDays(-3)
    # Windows PowerShell 5.1 passes a JSON array down the pipe as one object; assigning it first unrolls it.
    $recent = gh pr list --state merged --limit 10 --json number,title,mergedAt | ConvertFrom-Json
    $merged = $recent | Where-Object { [datetime]$_.mergedAt -ge $since } | Select-Object -First 5
    $open = gh pr list --state open --json number,title,isDraft | ConvertFrom-Json
    $specs = gh issue list --state open --label ready-for-agent --limit 50 --json number,title,blockedBy | ConvertFrom-Json
    $specs = @($specs | ForEach-Object { $_ })
    $unblocked = $specs | Where-Object { -not ($_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' }) }
    $blocked = $specs | Where-Object { $_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' } }

    $lines = @('Where the work stands (from GitHub, at session start):')
    $lines += '- Merged in the last 3 days: ' + $(if ($merged) { ($merged | ForEach-Object { "#$($_.number) $($_.title)" }) -join '; ' } else { 'none' })
    $lines += '- Open PRs: ' + $(if ($open) { ($open | ForEach-Object { "#$($_.number)$(if ($_.isDraft) { ' (draft)' }) $($_.title)" }) -join '; ' } else { 'none' })
    $lines += '- Specs ready to start (ready-for-agent, no open blocker): ' + $(if ($unblocked) { ($unblocked | ForEach-Object { "#$($_.number) $($_.title)" }) -join '; ' } else { 'none' })
    if ($blocked) {
        $lines += '- Specs still blocked: ' + (($blocked | ForEach-Object {
            "#$($_.number) by " + (($_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' } | ForEach-Object { "#$($_.number)" }) -join ', ')
        }) -join '; ')
    }
    $lines += 'Propose the next step from this. Start nothing that needs the owner (a domain decision, the GPU, their data) without asking.'
    [Console]::Out.Write(($lines -join "`n"))
}
catch {
    exit 0
}
