# Deployment

PulseWatch is deployed as four runtime pieces:

1. Angular frontend
2. .NET API
3. Background worker
4. SQL Server database

ML model artifacts are stored on disk, outside the public web root. Configuration uses environment variables. Do not commit secrets, `.env`, or `appsettings.*.local.json`.

## Configuration

| Variable | Used by | Purpose |
| --- | --- | --- |
| `ConnectionStrings__PulseWatch` | API, Worker | SQL Server connection string |
| `ModelStorage__RootPath` | API, Worker | Model artifact directory |
| `Cors__AllowedOrigins__0` | API | Allowed browser origin |
| `Swagger__Enabled` | API | Enables Swagger outside Development |
| `TelemetrySimulation__Enabled` | Worker | Turns the simulator on or off |
| `TelemetrySimulation__MaxCatchUpMinutes` | Worker | Catch-up window after downtime |
| `ASPNETCORE_ENVIRONMENT` | API | Hosting environment |
| `DOTNET_ENVIRONMENT` | Worker | Hosting environment |
| `MSSQL_SA_PASSWORD` | Docker Compose | SQL Server SA password |

Tracked `appsettings.json` files use Windows authentication and contain no password. Local SQL authentication belongs in gitignored `appsettings.Development.local.json` files or in environment variables.

## Local Windows deployment

This is the verified procedure for a workstation with .NET 10, Node.js, SQL Server, and `sqlcmd`.

Prerequisites:

- .NET 10 SDK
- Node.js 20+ and npm
- SQL Server
- `sqlcmd`

If the database uses SQL authentication, copy the example files and replace the placeholder password:

```powershell
copy backend\src\PulseWatch.API\appsettings.Development.local.json.example backend\src\PulseWatch.API\appsettings.Development.local.json
copy backend\src\PulseWatch.Worker\appsettings.Development.local.json.example backend\src\PulseWatch.Worker\appsettings.Development.local.json
```

From the repository root:

```powershell
powershell -File scripts/start-local.ps1
```

The script:

1. Resolves the connection string from `ConnectionStrings__PulseWatch`, a gitignored local settings file, or Windows authentication
2. Applies schema, migrations, and seed data
3. Starts the API on `http://localhost:5080`
4. Starts the worker with a 180-minute catch-up window
5. Starts the Angular dashboard on `http://localhost:4200`
6. Checks `/api/health` and `/api/metrics/summary`

Stop the recorded processes:

```powershell
powershell -File scripts/stop-local.ps1
```

### Manual local start

```powershell
powershell -File database/schema/apply-schema.ps1 -Server ".\SQLEXPRESS"
$env:ModelStorage__RootPath = "$PWD\backend\artifacts\models"
cd backend
dotnet run --project src/PulseWatch.API --launch-profile http
```

In a second terminal:

```powershell
cd backend
dotnet run --project src/PulseWatch.Worker
```

In a third terminal:

```powershell
cd frontend/pulsewatch-web
npm install
npm start
```

Verify:

- [http://localhost:5080/api/health](http://localhost:5080/api/health)
- [http://localhost:5080/swagger](http://localhost:5080/swagger)
- [http://localhost:4200](http://localhost:4200)

## Docker Compose

Docker is optional. Copy the example environment file and replace the placeholder password:

```powershell
copy .env.example .env
```

Then:

```powershell
docker compose up --build
```

Services:

| Service | Host URL or role |
| --- | --- |
| `web` | [http://localhost:8080](http://localhost:8080) |
| `api` | [http://localhost:5080](http://localhost:5080) |
| `worker` | Telemetry simulation and background training |
| `sqlserver` | SQL Server on port 1433 |
| `db-init` | Applies schema, migrations, and seed data |
| `model-data` | Shared ML artifact volume mounted at `/data/models` |

The Angular container reads `config.json` and calls `/api` on the same origin. nginx proxies those requests to the API container.

Compose reads `MSSQL_SA_PASSWORD` from `.env`. The committed `.env.example` contains only a placeholder.

## Model artifacts

Local default: `backend/artifacts/models`

Override with `ModelStorage__RootPath`. The API and worker must share the same directory or volume so a model trained by one process can be loaded by the other.

## Demo checklist

1. Health returns `Healthy` for the API and database.
2. The dashboard shows the three seeded endpoints.
3. The worker writes new one-minute buckets.
4. Forecast training succeeds after at least 150 contiguous minutes of history.
5. Model management lists versions without artifact paths.

## Verification on 2026-12-28

The local Windows procedure was executed with `scripts/start-local.ps1`.

- `/api/health` returned API Healthy and database Healthy.
- The Angular dashboard loaded live summary cards, charts, anomalies, forecasts, and model versions.
- After catch-up, each seeded endpoint had at least 181 one-minute observations.
- Traffic forecast training succeeded for Payments, Orders, and Inventory.
- Docker Compose was not executed on that machine because Docker was not installed.
