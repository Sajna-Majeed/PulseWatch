param(
    [switch]$SkipSchema,
    [switch]$Restart,
    [string]$Server = $(if ($env:PULSEWATCH_SQL_SERVER) { $env:PULSEWATCH_SQL_SERVER } else { ".\SQLEXPRESS" })
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$runRoot = Join-Path $repoRoot ".run"
$logRoot = Join-Path $runRoot "logs"
$modelRoot = if ($env:ModelStorage__RootPath) { $env:ModelStorage__RootPath } else { Join-Path $repoRoot "backend\artifacts\models" }
$apiUrl = "http://localhost:5080"
$webUrl = "http://localhost:4200"

New-Item -ItemType Directory -Force -Path $runRoot, $logRoot, $modelRoot | Out-Null

function Get-JsonConnectionString([string]$Path) {
    if (-not (Test-Path $Path)) {
        return $null
    }

    $json = Get-Content -Path $Path -Raw | ConvertFrom-Json
    return $json.ConnectionStrings.PulseWatch
}

function Get-ConnectionString {
    if (-not [string]::IsNullOrWhiteSpace($env:ConnectionStrings__PulseWatch)) {
        return $env:ConnectionStrings__PulseWatch
    }

    $apiLocal = Get-JsonConnectionString (Join-Path $repoRoot "backend\src\PulseWatch.API\appsettings.Development.local.json")
    if (-not [string]::IsNullOrWhiteSpace($apiLocal)) {
        return $apiLocal
    }

    return "Server=$Server;Database=PulseWatch;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;"
}

function Get-ConnectionPart([string]$ConnectionString, [string[]]$Keys) {
    foreach ($part in $ConnectionString.Split(";")) {
        $pair = $part.Split("=", 2)
        if ($pair.Count -ne 2) {
            continue
        }

        $name = $pair[0].Trim()
        foreach ($key in $Keys) {
            if ($name -ieq $key) {
                return $pair[1].Trim()
            }
        }
    }

    return $null
}

function Test-HttpOk([string]$Url) {
    try {
        $response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5
        return $response.StatusCode -ge 200 -and $response.StatusCode -lt 500
    }
    catch {
        return $false
    }
}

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

function Stop-PortProcess([int]$Port) {
    $listeners = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue
    foreach ($listener in $listeners) {
        if ($listener.OwningProcess) {
            Stop-ProcessTree $listener.OwningProcess
        }
    }
}

function Start-LoggedProcess([string]$Name, [string]$FilePath, [string[]]$ArgumentList, [string]$WorkingDirectory) {
    $stdout = Join-Path $logRoot "$Name.out.log"
    $stderr = Join-Path $logRoot "$Name.err.log"
    $process = Start-Process -FilePath $FilePath -ArgumentList $ArgumentList -WorkingDirectory $WorkingDirectory -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru -WindowStyle Hidden
    Set-Content -Path (Join-Path $runRoot "$Name.pid") -Value $process.Id
    return $process
}

function Wait-ForUrl([string]$Url, [int]$TimeoutSeconds) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-HttpOk $Url) {
            return
        }
        Start-Sleep -Seconds 2
    }

    throw "Timed out waiting for $Url. Check logs in $logRoot."
}

$connectionString = Get-ConnectionString
$env:ConnectionStrings__PulseWatch = $connectionString
$env:ModelStorage__RootPath = $modelRoot
$env:TelemetrySimulation__MaxCatchUpMinutes = "180"

if ($Restart) {
    Stop-RecordedProcess "web"
    Stop-RecordedProcess "worker"
    Stop-RecordedProcess "api"
    Stop-PortProcess 4200
    Stop-PortProcess 5080
    Start-Sleep -Seconds 2
}

if (-not $SkipSchema) {
    $schemaServer = Get-ConnectionPart $connectionString @("Server", "Data Source")
    if ([string]::IsNullOrWhiteSpace($schemaServer)) {
        $schemaServer = $Server
    }

    $sqlUser = Get-ConnectionPart $connectionString @("User Id", "UID", "User")
    $sqlPassword = Get-ConnectionPart $connectionString @("Password", "PWD")
    $schemaScript = Join-Path $repoRoot "database\schema\apply-schema.ps1"

    if ([string]::IsNullOrWhiteSpace($sqlUser)) {
        & $schemaScript -Server $schemaServer
    }
    else {
        & $schemaScript -Server $schemaServer -User $sqlUser -Password $sqlPassword
    }
}

$backendRoot = Join-Path $repoRoot "backend"
if (-not (Test-HttpOk "$apiUrl/api/health")) {
    Write-Host "Starting PulseWatch API..."
    Start-LoggedProcess "api" "dotnet" @("run", "--project", "src/PulseWatch.API", "--launch-profile", "http") $backendRoot | Out-Null
}

Wait-ForUrl "$apiUrl/api/health" 120

$workerPidFile = Join-Path $runRoot "worker.pid"
$workerRunning = $false
if (Test-Path $workerPidFile) {
    $workerPid = 0
    [void][int]::TryParse((Get-Content $workerPidFile | Select-Object -First 1), [ref]$workerPid)
    $workerRunning = [bool](Get-Process -Id $workerPid -ErrorAction SilentlyContinue)
}

if (-not $workerRunning) {
    Write-Host "Starting PulseWatch Worker..."
    Start-LoggedProcess "worker" "dotnet" @("run", "--project", "src/PulseWatch.Worker") $backendRoot | Out-Null
}

$frontendRoot = Join-Path $repoRoot "frontend\pulsewatch-web"
if (-not (Test-Path (Join-Path $frontendRoot "node_modules"))) {
    Write-Host "Installing frontend packages..."
    Push-Location $frontendRoot
    try {
        npm install
        if ($LASTEXITCODE -ne 0) {
            throw "npm install failed."
        }
    }
    finally {
        Pop-Location
    }
}

if (-not (Test-HttpOk $webUrl)) {
    Write-Host "Starting Angular dashboard..."
    $npmCmd = if (Get-Command npm.cmd -ErrorAction SilentlyContinue) { (Get-Command npm.cmd).Source } else { "npm" }
    Start-LoggedProcess "web" $npmCmd @("start", "--", "--host", "127.0.0.1", "--port", "4200") $frontendRoot | Out-Null
}

Wait-ForUrl $webUrl 180

$health = Invoke-RestMethod -Uri "$apiUrl/api/health"
$summary = Invoke-RestMethod -Uri "$apiUrl/api/metrics/summary"

Write-Host "PulseWatch is running."
Write-Host "Dashboard: $webUrl"
Write-Host "API:       $apiUrl"
Write-Host "Swagger:   $apiUrl/swagger"
Write-Host ("Health:    {0} / database {1}" -f $health.data.status, $health.data.database)
Write-Host ("Summary:   {0} endpoints, {1} requests" -f $summary.data.totalEndpoints, $summary.data.totalRequests)
