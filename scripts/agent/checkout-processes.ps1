# The processes a checkout (the repo or a worktree) runs, told apart by the path in their command line or executable:
# its test hosts, its e2e dev server (`ng serve --port`) and Playwright, its AppHost and the services and dev server
# (`ng serve --host`) the AppHost started. The main checkout's path also starts every worktree's under
# .claude/worktrees, so those are left out of the main checkout's.
# Usage: powershell -NoProfile -File scripts/agent/checkout-processes.ps1 <action> [port]
#   stop-tests     stop this checkout's test hosts, e2e dev server and Playwright (with the browsers under them)
#   stop-apphost   stop this checkout's AppHost and what it started, also one apphost.ps1 didn't start
#   holder <port>  the checkout whose process listens on the port, or nothing
#   running        one line per checkout with an AppHost or an e2e dev server up, for the session-start note
param(
    [Parameter(Mandatory)][ValidateSet('stop-tests', 'stop-apphost', 'holder', 'running')][string]$Action,
    [int]$Port
)

$root = (git rev-parse --show-toplevel).Trim() -replace '/', '\'

# The checkout a process belongs to: the path in front of its src\ or web\ folder.
function Get-Checkout($process) {
    if ("$($process.ExecutablePath) $($process.CommandLine)" -match '([A-Za-z]:\\[^"]*?)\\(src|web)\\') { return $Matches[1] }
    return $null
}

function Get-Own([scriptblock]$kind) {
    @(Get-CimInstance Win32_Process | Where-Object { (Get-Checkout $_) -eq $root -and (& $kind $_) })
}

$tests = {
    param($p)
    ($p.Name -match '^(dotnet|testhost)' -and $p.CommandLine -like '*testhost*') -or
    ($p.Name -eq 'node.exe' -and ($p.CommandLine -match 'ng\.js"? serve --port' -or $p.CommandLine -like '*playwright*'))
}
$apphost = {
    param($p)
    "$($p.ExecutablePath) $($p.CommandLine)" -like "*$root\src\*" -or
    ($p.Name -eq 'node.exe' -and $p.CommandLine -match 'ng\.js"? serve --host')
}

function Stop-Tree($processes) {
    # The whole tree, so a Playwright worker's browsers go with it; a child already gone with its parent is no error.
    $processes | ForEach-Object { taskkill /T /F /PID $_.ProcessId 2>$null | Out-Null }
    $processes.Count
}

switch ($Action) {
    'stop-tests' { "ok   stop  $(Stop-Tree (Get-Own $tests)) test process(es) stopped" }
    'stop-apphost' { Stop-Tree (Get-Own $apphost) }
    'holder' {
        $listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($listener) { Get-Checkout (Get-CimInstance Win32_Process -Filter "ProcessId = $($listener.OwningProcess)") }
    }
    'running' {
        $listening = @{}
        Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | ForEach-Object { $listening[[int]$_.OwningProcess] += @($_.LocalPort) }
        Get-CimInstance Win32_Process | Where-Object { $listening.ContainsKey([int]$_.ProcessId) } | ForEach-Object {
            $checkout = Get-Checkout $_
            if (-not $checkout) { return }
            $what = if ($_.Name -like 'SatisfactoryLedger.AppHost*') { 'AppHost' }
                    elseif ($_.CommandLine -match 'ng\.js"? serve --port') { 'e2e dev server' }
                    else { return }
            $since = $_.CreationDate.ToString('yyyy-MM-dd HH:mm', [Globalization.CultureInfo]::InvariantCulture)
            "$what of $(Split-Path $checkout -Leaf) since $since, holds port $(($listening[[int]$_.ProcessId] | Sort-Object -Unique) -join ', ')"
        }
    }
}
