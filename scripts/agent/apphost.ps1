# Starts, stops or shows the AppHost of the checkout this script runs in, outside the shell that runs it.
# Claude Code stops the background commands it started when memory runs low; a process Windows' WMI service started
# has no parent in that shell, so it is left alone and Windows handles the low memory as for any other program.
# Usage: powershell -NoProfile -File scripts/agent/apphost.ps1 start | stop | status | build
#   build   builds the web app anew for the running AppHost, which serves it at the next refresh of the page
param([ValidateSet('start', 'stop', 'status', 'build')][string]$Action = 'status')

$root = (git rev-parse --show-toplevel).Trim()
$gitDir = (git rev-parse --absolute-git-dir).Trim()
$log = Join-Path $gitDir 'apphost.log'
$pidFile = Join-Path $gitDir 'apphost.pid'
$web = 'http://localhost:4200'

function Get-Running {
    if (-not (Test-Path $pidFile)) { return $null }
    $id = [int](Get-Content $pidFile)
    $process = Get-CimInstance Win32_Process -Filter "ProcessId = $id" -ErrorAction SilentlyContinue
    if ($process -and $process.CommandLine -like '*SatisfactoryLedger.AppHost*') { return $id }
    return $null
}

function Get-DashboardLink {
    if (-not (Test-Path $log)) { return $null }
    $found = Select-String -Path $log -Pattern 'https://localhost:\d+/login\?t=[0-9a-f]+' | Select-Object -Last 1
    if ($found) { return $found.Matches[0].Value }
    return $null
}

function Test-Web {
    try { return (Invoke-WebRequest $web -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200 } catch { return $false }
}

function Write-Status([int]$id) {
    $branch = (git -C $root branch --show-current).Trim()
    "running  pid $id, $branch at $((git -C $root log -1 --format='%h %s').Trim())"
    "app        $web$(if (-not (Test-Web)) { ' (not answering yet)' })"
    "dashboard  $(Get-DashboardLink)"
    "log        $log"
}

switch ($Action) {
    'status' {
        $id = Get-Running
        if ($id) { Write-Status $id } else { 'stopped' }
    }
    'build' {
        $buildLog = Join-Path $gitDir 'web-app-build.log'
        cmd.exe /c "cd /d `"$root\web`" && npm run app:build > `"$buildLog`" 2>&1"
        if ($LASTEXITCODE -ne 0) { "FAIL  build  the end of $($buildLog):"; Get-Content $buildLog -Tail 25; exit 1 }
        'ok   build  refresh the page to see it'
    }
    'stop' {
        $id = Get-Running
        # The whole tree: dotnet run, the AppHost, Aspire's orchestrator and the services it started.
        if ($id) { taskkill /T /F /PID $id | Out-Null }
        Remove-Item $pidFile -ErrorAction SilentlyContinue
        # Then this checkout's AppHost processes outside that tree: one this script didn't start, or a service left
        # running when its AppHost was killed, which locks the build of the next start.
        $left = & (Join-Path $PSScriptRoot 'checkout-processes.ps1') stop-apphost
        if (-not $id -and -not $left) { 'stopped already'; break }
        "stopped  $(if ($id) { "pid $id" })$(if ($left) { " $left process(es) outside the script's" }) (its containers keep running, and the next start uses them)"
    }
    'start' {
        $id = Get-Running
        if ($id) { 'running already'; Write-Status $id; break }
        # Another checkout's AppHost holds the ports: this one's would fail, and 4200 would keep answering for the other.
        foreach ($port in 4200, 22221) {
            $listener = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
            if (-not $listener) { continue }
            $holder = & (Join-Path $PSScriptRoot 'checkout-processes.ps1') holder $port
            $by = "pid $($listener.OwningProcess)"
            if ($holder -eq ($root -replace '/', '\')) { "FAIL  port $port is held by this checkout's AppHost ($by), started without this script: apphost.ps1 stop, then start" }
            elseif ($holder) { "FAIL  port $port is held by the AppHost of $holder ($by): apphost.ps1 stop there first" }
            else { "FAIL  port $port is held by $by, $((Get-Process -Id $listener.OwningProcess -ErrorAction SilentlyContinue).ProcessName), no checkout's" }
            exit 1
        }
        # Its build leaves no idle workers behind: about 1 GB, for 10 to 15 minutes.
        $command = "cmd.exe /c cd /d `"$root`" && set MSBUILDDISABLENODEREUSE=1&& dotnet run --project src\SatisfactoryLedger.AppHost > `"$log`" 2>&1"
        $hidden = New-CimInstance -ClassName Win32_ProcessStartup -ClientOnly -Property @{ ShowWindow = [uint16]0 }
        $started = Invoke-CimMethod -ClassName Win32_Process -MethodName Create `
            -Arguments @{ CommandLine = $command; CurrentDirectory = $root; ProcessStartupInformation = $hidden }
        if ($started.ReturnValue -ne 0) { "FAIL  Win32_Process.Create returned $($started.ReturnValue)"; exit 1 }
        $id = $started.ProcessId
        Set-Content -Path $pidFile -Value $id
        # The pid is cmd's; the AppHost runs under it, so stop takes the tree from there.
        $waited = 0
        while (-not (Test-Web) -and $waited -lt 300) {
            if (-not (Get-CimInstance Win32_Process -Filter "ProcessId = $id" -ErrorAction SilentlyContinue)) {
                "FAIL  the AppHost stopped while starting; the end of $($log):"
                Get-Content $log -Tail 15
                exit 1
            }
            Start-Sleep -Seconds 5
            $waited += 5
        }
        Write-Status $id
    }
}
