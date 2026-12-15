# SessionStart hook: where the work stands, so a fresh session (after /clear) picks up from GitHub instead of memory.
# Prints plain text; Claude Code adds a SessionStart hook's output to the session's context. It stays silent when gh
# can't reach GitHub, so a session never fails to start because of it.
$ErrorActionPreference = 'Stop'
try {
    $since = (Get-Date).ToUniversalTime().AddDays(-3)
    # Windows PowerShell 5.1 passes a JSON array down the pipe as one object; assigning it first unrolls it.
    $recent = gh pr list --state merged --limit 10 --json number,title,mergedAt | ConvertFrom-Json
    $merged = $recent | Where-Object { [datetime]$_.mergedAt -ge $since } | Select-Object -First 5
    $open = gh pr list --state open --json number,title,isDraft,closingIssuesReferences | ConvertFrom-Json
    $specs = gh issue list --state open --label ready-for-agent --limit 50 --json number,title,blockedBy,labels | ConvertFrom-Json
    $specs = @($specs | ForEach-Object { $_ })

    # Started elsewhere: the in-progress label (worktree-setup.sh), a branch on GitHub named <kind>/<n>-<slug>, or an
    # open PR that closes it. Branches and PRs are read from GitHub, so sessions on other machines count too.
    $branches = @(git ls-remote --heads origin 2>$null | ForEach-Object { ($_ -split "`t")[1] -replace '^refs/heads/', '' })
    $prClosing = @{}
    foreach ($pr in @($open | ForEach-Object { $_ })) {
        foreach ($issue in @($pr.closingIssuesReferences | ForEach-Object { $_ })) { $prClosing[[int]$issue.number] = $pr.number }
    }
    function StartedBy($spec) {
        $signs = @()
        if ($spec.labels | Where-Object { $_.name -eq 'in-progress' }) { $signs += 'label' }
        $own = $branches | Where-Object { $_ -match "^[^/]+/$($spec.number)-" }
        if ($own) { $signs += 'branch ' + ($own -join ', ') }
        if ($prClosing.ContainsKey([int]$spec.number)) { $signs += "PR #$($prClosing[[int]$spec.number])" }
        $signs -join '; '
    }
    $started = @($specs | Where-Object { StartedBy $_ })
    $specs = @($specs | Where-Object { -not (StartedBy $_) })
    $unblocked = $specs | Where-Object { -not ($_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' }) }
    $blocked = $specs | Where-Object { $_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' } }

    $lines = @('Where the work stands (from GitHub, at session start):')
    $lines += '- Merged in the last 3 days: ' + $(if ($merged) { ($merged | ForEach-Object { "#$($_.number) $($_.title)" }) -join '; ' } else { 'none' })
    $lines += '- Open PRs: ' + $(if ($open) { ($open | ForEach-Object { "#$($_.number)$(if ($_.isDraft) { ' (draft)' }) $($_.title)" }) -join '; ' } else { 'none' })
    if ($started) {
        $lines += '- In progress elsewhere (leave these alone): ' + (($started | ForEach-Object { "#$($_.number) $($_.title) ($(StartedBy $_))" }) -join '; ')
    }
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
