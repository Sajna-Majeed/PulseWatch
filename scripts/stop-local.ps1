$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$runRoot = Join-Path $repoRoot ".run"

function Stop-ProcessTree([int]$ProcessId) {
    if ($ProcessId -le 0) {
        return
    }

    & taskkill.exe /PID $ProcessId /T /F 2>$null | Out-Null
}

function Stop-RecordedProcess([string]$Name) {
    $pidFile = Join-Path $runRoot "$Name.pid"
    if (-not (Test-Path $pidFile)) {
        return
    }

    $recordedPid = 0
    [void][int]::TryParse((Get-Content $pidFile | Select-Object -First 1), [ref]$recordedPid)
    Stop-ProcessTree $recordedPid
    Remove-Item $pidFile -ErrorAction SilentlyContinue
}

Stop-RecordedProcess "web"
Stop-RecordedProcess "worker"
Stop-RecordedProcess "api"

Write-Host "Stopped recorded PulseWatch processes."
