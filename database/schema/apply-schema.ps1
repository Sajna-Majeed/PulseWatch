param(
    [string]$Server = "localhost"
)

$ErrorActionPreference = "Stop"
$schemaRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

function Invoke-SqlFile([string]$Path) {
    Write-Host "Running $Path"
    & sqlcmd -S $Server -E -b -i $Path
    if ($LASTEXITCODE -ne 0) {
        throw "sqlcmd failed for $Path with exit code $LASTEXITCODE."
    }
}

Write-Host "Applying PulseWatch schema to $Server..."
Invoke-SqlFile (Join-Path $schemaRoot "001_create_database.sql")
Invoke-SqlFile (Join-Path $schemaRoot "002_create_tables.sql")
Write-Host "PulseWatch schema applied."
