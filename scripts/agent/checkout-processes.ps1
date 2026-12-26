# The processes a checkout (the repo or a worktree) runs, told apart by the path in their command line or executable:
# its test hosts, its e2e server (`serve.mjs` on dist\e2e, or dist\stack for the journeys) and Playwright, its AppHost and the services (from src\'s bin
# folders) and web app (`serve.mjs` on dist\app) the AppHost started. The main checkout's path also starts every worktree's under
# .claude/worktrees, so those are left out of the main checkout's.
# Usage: powershell -NoProfile -File scripts/agent/checkout-processes.ps1 <action> [port]
#   stop-tests     stop this checkout's test hosts, e2e server and Playwright (with the browsers under them)
#   stop-apphost   stop this checkout's AppHost and what it started, also one apphost.ps1 didn't start
#   holder <port>  the checkout whose process listens on the port, or nothing
#   running        one line per checkout with an AppHost or an e2e server up, for the session-start note
param(
    [Parameter(Mandatory)][ValidateSet('stop-tests', 'stop-apphost', 'holder', 'running')][string]$Action,
    [int]$Port
)

$root = (git rev-parse --show-toplevel).Trim() -replace '/', '\'

# The checkout a process belongs to: the path in front of its src\, web\ or tests\ folder, in its executable path or its
# command line. A path with a space in it isn't read: none of the checkouts has one, and a space is where an unquoted
# command line's next word starts.
function Get-Checkout($process) {
    foreach ($text in $process.ExecutablePath, $process.CommandLine) {
        if ("$text" -match '([A-Za-z]:(\\[^"\\\s]+)*?)\\(src|web|tests)\\') { return $Matches[1] }
    }
    return $null
}

function Get-Own([scriptblock]$isKind) {
    @(Get-CimInstance Win32_Process | Where-Object { (Get-Checkout $_) -eq $root -and (& $isKind $_) })
}

# The page tests' and the journeys' server and the build before it, and a dev server someone started by hand.
$e2eServer = 'serve[.]mjs.*dist.(e2e|stack)|ng[.]js"? serve --port'
$e2eBuild = 'ng\.js"? build --output-path dist/(e2e|stack)'
$isTest = {
    param($p)
    ($p.Name -match '^(dotnet|testhost)' -and $p.CommandLine -like '*testhost*') -or
    ($p.Name -eq 'node.exe' -and ($p.CommandLine -match $e2eServer -or $p.CommandLine -match $e2eBuild -or $p.CommandLine -like '*playwright*'))
}
# The services the AppHost built and started run from src\'s bin folders; a build or an editor naming a file under src\
# in its command line isn't one of them.
$isAppHost = {
    param($p)
    "$($p.ExecutablePath)".StartsWith("$root\src\", [StringComparison]::OrdinalIgnoreCase) -or
    ($p.Name -eq 'node.exe' -and $p.CommandLine -match 'serve[.]mjs.*dist.app|ng[.]js"? build --output-path dist/app')
}

function Stop-Tree($processes) {
    # The whole tree, so a Playwright worker's browsers go with it; a child already gone with its parent is no error.
    $processes | ForEach-Object { taskkill /T /F /PID $_.ProcessId 2>$null | Out-Null }
    @($processes).Count
}

switch ($Action) {
    'stop-tests' { "ok   stop  $(Stop-Tree (Get-Own $isTest)) test process(es) stopped" }
    'stop-apphost' { Stop-Tree (Get-Own $isAppHost) }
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
                    elseif ($_.CommandLine -match $e2eServer) { 'e2e server' }
                    else { return }
            $since = $_.CreationDate.ToString('yyyy-MM-dd HH:mm', [Globalization.CultureInfo]::InvariantCulture)
            "$what of $(Split-Path $checkout -Leaf) since $since, holds port $(($listening[[int]$_.ProcessId] | Sort-Object -Unique) -join ', ')"
        }
    }
}
