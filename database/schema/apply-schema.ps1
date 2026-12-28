param(
    [string]$Server = ".\SQLEXPRESS",
    [string]$User,
    [string]$Password
)

$ErrorActionPreference = "Stop"
$schemaRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$databaseRoot = Split-Path -Parent $schemaRoot

function Invoke-SqlFile([string]$Path) {
    Write-Host "Running $Path"
    if ([string]::IsNullOrWhiteSpace($User)) {
        & sqlcmd -S $Server -E -b -i $Path
    }
    else {
        $previousPassword = $env:SQLCMDPASSWORD
        $env:SQLCMDPASSWORD = $Password
        try {
            & sqlcmd -S $Server -U $User -b -i $Path
        }
        finally {
            if ($null -eq $previousPassword) {
                Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue
            }
            else {
                $env:SQLCMDPASSWORD = $previousPassword
            }
        }
    }

    if ($LASTEXITCODE -ne 0) {
        throw "sqlcmd failed for $Path with exit code $LASTEXITCODE."
    }
}

Write-Host "Applying PulseWatch schema to $Server..."
Invoke-SqlFile (Join-Path $schemaRoot "001_create_database.sql")
Invoke-SqlFile (Join-Path $databaseRoot "migrations\001_prompt01_schema.sql")
Invoke-SqlFile (Join-Path $schemaRoot "002_create_tables.sql")
Invoke-SqlFile (Join-Path $databaseRoot "migrations\002_prompt04_anomaly_model_version.sql")
Invoke-SqlFile (Join-Path $databaseRoot "migrations\003_prompt09_query_indexes.sql")
Invoke-SqlFile (Join-Path $databaseRoot "seed\001_development_seed.sql")
Write-Host "PulseWatch schema, migration, and seed data applied."
