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
    $specs = gh issue list --state open --label ready-for-agent --limit 50 --json number,title,blockedBy,labels,subIssuesSummary | ConvertFrom-Json
    $specs = @($specs | ForEach-Object { $_ })
    # A spec whose tickets are all closed is done, though nothing closed it: it's for closing, not for starting.
    function AllTicketsClosed($spec) { $spec.subIssuesSummary.total -gt 0 -and $spec.subIssuesSummary.completed -eq $spec.subIssuesSummary.total }
    $allClosed = @($specs | Where-Object { AllTicketsClosed $_ })
    $specs = @($specs | Where-Object { -not (AllTicketsClosed $_) })

    # Started: the in-progress label (worktree-setup.sh), a branch on GitHub named <kind>/<n>-<slug>, or an open PR that
    # closes it. Branches and PRs are read from GitHub, so sessions on other machines count too. A failed ls-remote only
    # loses the branch sign; it never prompts for credentials. The issue this checkout's branch names is this session's.
    $branches = @()
    try {
        $env:GIT_TERMINAL_PROMPT = '0'
        $ErrorActionPreference = 'Continue'
        $branches = @(git ls-remote --heads origin 2>$null | ForEach-Object { ($_ -split "`t")[1] -replace '^refs/heads/', '' })
    }
    catch { }
    finally { $ErrorActionPreference = 'Stop' }
    $mine = if ((git branch --show-current) -match '^[^/]+/([0-9]+)-') { [int]$Matches[1] } else { 0 }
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
    $claims = @($specs | ForEach-Object { [pscustomobject]@{ spec = $_; signs = (StartedBy $_) } })
    $here = @($claims | Where-Object { $_.spec.number -eq $mine } | ForEach-Object { $_.spec })
    $started = @($claims | Where-Object { $_.signs -and $_.spec.number -ne $mine })
    $specs = @($claims | Where-Object { -not $_.signs -and $_.spec.number -ne $mine } | ForEach-Object { $_.spec })
    $unblocked = $specs | Where-Object { -not ($_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' }) }
    $blocked = $specs | Where-Object { $_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' } }

    $lines = @('Where the work stands (from GitHub, at session start):')
    $lines += '- Merged in the last 3 days: ' + $(if ($merged) { ($merged | ForEach-Object { "#$($_.number) $($_.title)" }) -join '; ' } else { 'none' })
    $lines += '- Open PRs: ' + $(if ($open) { ($open | ForEach-Object { "#$($_.number)$(if ($_.isDraft) { ' (draft)' }) $($_.title)" }) -join '; ' } else { 'none' })
    if ($here) {
        $lines += "- This checkout's branch works on: " + (($here | ForEach-Object { "#$($_.number) $($_.title)" }) -join '; ')
    }
    if ($started) {
        $lines += '- In progress elsewhere (leave these alone): ' + (($started | ForEach-Object { "#$($_.spec.number) $($_.spec.title) ($($_.signs))" }) -join '; ')
    }
    if ($allClosed) {
        $lines += '- Specs whose tickets are all closed (propose closing them, not starting them): ' + (($allClosed | ForEach-Object { $signs = StartedBy $_; "#$($_.number) $($_.title) ($($_.subIssuesSummary.completed) of $($_.subIssuesSummary.total) closed$(if ($signs) { '; still ' + $signs }))" }) -join '; ')
    }
    $lines += '- Specs ready to start (ready-for-agent, no open blocker): ' + $(if ($unblocked) { ($unblocked | ForEach-Object { "#$($_.number) $($_.title)" }) -join '; ' } else { 'none' })
    if ($blocked) {
        $lines += '- Specs still blocked: ' + (($blocked | ForEach-Object {
            "#$($_.number) by " + (($_.blockedBy.nodes | Where-Object { $_.state -eq 'OPEN' } | ForEach-Object { "#$($_.number)" }) -join ', ')
        }) -join '; ')
    }
    # The review runs every ten step logs of a feature or a fix, by their Kind line (skill step-log): counted from the
    # commit that added the newest review, or the later one that added its "## Closed" section, so a card's Status line
    # changing doesn't reset the count.
    $review = git log -1 --diff-filter=A --format=%H -- docs/architecture/reviews
    $closed = git log -1 --format=%H -G '^## Closed$' -- docs/architecture/reviews
    if ($review -and $closed -and $closed -ne $review) {
        git merge-base --is-ancestor $review $closed
        if ($LASTEXITCODE -eq 0) { $review = $closed }
    }
    if ($review) {
        $logsSinceReview = @(git log --diff-filter=A --format= --name-only "$review..HEAD" -- docs/guide/log |
            Where-Object { $_ -and (Test-Path $_) -and (Select-String -Path $_ -Pattern '^\*\*Kind:\*\* (feature|fix)\s*$' -Quiet) }).Count
        if ($logsSinceReview -ge 10) {
            $lines += "- Architecture review due: $logsSinceReview features and fixes since the last one (/improve-codebase-architecture; propose it before new work)"
        }
    }
    # A neighbour's AppHost holds the ports this session's would need, and a killed run's server and browsers hold memory.
    try {
        $running = @(& "$PSScriptRoot/../../scripts/agent/checkout-processes.ps1" running)
        if ($running) { $lines += '- Running on this machine: ' + ($running -join '; ') }
    }
    catch { }
    $lines += 'Propose the next step from this. Start nothing that needs the owner (a domain decision, the GPU, their data) without asking.'
    [Console]::Out.Write(($lines -join "`n"))
}
catch {
    exit 0
}
