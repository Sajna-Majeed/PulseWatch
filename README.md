# PulseWatch

Intelligent API monitoring and predictive analytics for developers and small engineering teams.

PulseWatch records one-minute API telemetry, detects unusual response-time behaviour with ML.NET, forecasts near-term traffic, and presents the results in an Angular dashboard. The current MVP uses a deterministic telemetry simulator so the full monitoring loop can be demonstrated without attaching live production probes.

![PulseWatch dashboard](docs/screenshots/dashboard.png)

## Business problem

Many API monitors still depend on fixed rules such as “alert when response time exceeds 1000 ms” or “alert when errors exceed 5%”. Those thresholds miss unusual behaviour that stays below the configured limit, and they also fire on expected daily patterns.

PulseWatch learns recent API behaviour and flags deviations from that history. It also forecasts request volume for the next 30 minutes so teams can see likely load before it arrives.

## Features

- Register, edit, enable, disable, and safely delete monitored endpoints
- Collect and store one-minute metric buckets in SQL Server
- Query historical request counts, response times, error rates, and dashboard summaries
- Detect response-time spikes with ML.NET SSA
- Forecast one-minute request volume for a 30-minute horizon
- Train models in the background, keep version history, and activate only complete artifacts
- Review anomalies, forecasts, and model evaluation from the Angular workspace
- Filter dashboard charts by UTC window and endpoint, with missing minutes left blank

## Screenshots

| Dashboard | Endpoints |
| --- | --- |
| ![Dashboard](docs/screenshots/dashboard.png) | ![Endpoints](docs/screenshots/endpoints.png) |

| Endpoint details | Anomaly history |
| --- | --- |
| ![Endpoint details](docs/screenshots/endpoint-details.png) | ![Anomalies](docs/screenshots/anomalies.png) |

| Traffic forecast | Model management |
| --- | --- |
| ![Forecast](docs/screenshots/forecasts.png) | ![Models](docs/screenshots/models.png) |

## Architecture

PulseWatch is a modular monolith. The API and worker share application, persistence, and ML libraries. Angular talks only to the REST API.

```mermaid
flowchart LR
    Browser[Angular dashboard] --> Api[PulseWatch.API]
    Worker[PulseWatch.Worker] --> Sql[(SQL Server)]
    Api --> Sql
    Worker --> Models[Model artifact store]
    Api --> Models
    Worker --> Simulator[Telemetry simulator]
    Api --> Ml[ML.NET SSA models]
    Worker --> Ml
```

| Project | Responsibility |
| --- | --- |
| `PulseWatch.Domain` | Entities and domain rules |
| `PulseWatch.Application` | Use cases, DTOs, and service interfaces |
| `PulseWatch.Infrastructure` | Dapper repositories and SQL Server access |
| `PulseWatch.ML` | SSA detection, forecasting, and artifact storage |
| `PulseWatch.API` | REST endpoints, Swagger, CORS, and health |
| `PulseWatch.Worker` | Telemetry simulation and background processing |
| `frontend/pulsewatch-web` | Angular 21 monitoring workspace |

More detail: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## Technology stack

| Layer | Technologies |
| --- | --- |
| Backend | .NET 10, ASP.NET Core, Dapper, SQL Server, Serilog, Swagger |
| Machine learning | ML.NET 6.0.0, Microsoft.ML.TimeSeries, SSA spike detection, SSA forecasting |
| Frontend | Angular 21, TypeScript, Angular Material, Chart.js, ng2-charts |
| Data | SQL Server, version-controlled schema and migrations |
| Testing | xUnit, Angular unit tests |
| Deployment | Environment variables, optional Docker Compose, local PowerShell scripts |

## Database

SQL Server stores endpoints, one-minute metrics, model runs, anomalies, and forecasts. All `DATETIME2` values are UTC.

```mermaid
erDiagram
    MonitoredEndpoint ||--o{ MetricBucket : records
    MonitoredEndpoint ||--o{ ModelRun : trains
    MonitoredEndpoint ||--o{ AnomalyEvent : raises
    MonitoredEndpoint ||--o{ ForecastResult : forecasts
    ModelRun ||--o{ AnomalyEvent : detects
    ModelRun ||--o{ ForecastResult : produces
```

Full design: [docs/DATABASE_DESIGN.md](docs/DATABASE_DESIGN.md)

## ML.NET

Response-time monitoring uses `DetectSpikeBySsa`. Traffic forecasting uses `ForecastBySsa` with a 30-minute horizon. Training jobs are queued as `Pending` model runs and processed in the background. A version becomes active only after training succeeds and the versioned artifact can be loaded. Public APIs never return model file paths.

Measured synthetic results are documented in [docs/ML_DOCUMENTATION.md](docs/ML_DOCUMENTATION.md). Those figures describe the deterministic test series only. They are not a production accuracy claim. On the noisy seasonal holdout, the recent-average baseline had lower error than SSA.

## API

Base URL for local development: `http://localhost:5080`

| Area | Routes |
| --- | --- |
| Health | `GET /api/health` |
| Endpoints | `GET/POST /api/endpoints`, `GET/PUT/DELETE /api/endpoints/{id}`, enable/disable |
| Metrics | `GET /api/metrics/summary`, `GET /api/metrics/history` |
| Anomalies | `GET /api/anomalies`, `POST /api/anomalies/detect/{endpointId}` |
| Forecasts | `POST /api/forecasts/train/{endpointId}`, `GET /api/forecasts/{endpointId}`, evaluation |
| Models | `POST /api/models/train`, job status, list, details, evaluation |

Responses use a consistent envelope with `success`, `data`, `message`, `errors`, and `timestampUtc`. Full reference: [docs/API_DOCUMENTATION.md](docs/API_DOCUMENTATION.md)

Swagger UI: [http://localhost:5080/swagger](http://localhost:5080/swagger)

## Setup

### Prerequisites

- .NET 10 SDK
- Node.js 20+ and npm
- SQL Server, for example SQL Server Express
- `sqlcmd`

### Configuration

Tracked settings use Windows authentication and contain no passwords. Override configuration with environment variables:

| Variable | Purpose |
| --- | --- |
| `ConnectionStrings__PulseWatch` | SQL Server connection string |
| `ModelStorage__RootPath` | Directory for ML.NET artifacts |
| `Cors__AllowedOrigins__0` | Allowed frontend origin |
| `TelemetrySimulation__MaxCatchUpMinutes` | Worker catch-up window |
| `Swagger__Enabled` | Enables Swagger outside Development |

If SQL Server requires SQL authentication, copy the example files and keep the real files untracked:

```powershell
copy backend\src\PulseWatch.API\appsettings.Development.local.json.example backend\src\PulseWatch.API\appsettings.Development.local.json
copy backend\src\PulseWatch.Worker\appsettings.Development.local.json.example backend\src\PulseWatch.Worker\appsettings.Development.local.json
```

Replace the placeholder password before starting the applications. Do not commit those files.

### Local deployment

From the repository root:

```powershell
powershell -File scripts/start-local.ps1
```

The script applies the schema, starts the API, worker, and Angular dashboard, then checks health and the metrics summary. Stop the recorded processes with:

```powershell
powershell -File scripts/stop-local.ps1
```

Manual steps and Docker Compose are documented in [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md).

### Manual start

```powershell
powershell -File database/schema/apply-schema.ps1 -Server ".\SQLEXPRESS"
cd backend
dotnet run --project src/PulseWatch.API --launch-profile http
dotnet run --project src/PulseWatch.Worker
cd ../frontend/pulsewatch-web
npm install
npm start
```

- Dashboard: [http://localhost:4200](http://localhost:4200)
- API: [http://localhost:5080](http://localhost:5080)
- Health: [http://localhost:5080/api/health](http://localhost:5080/api/health)

## Demo

1. Start the stack and open [http://localhost:4200](http://localhost:4200).
2. Confirm the dashboard shows Payments, Orders, and Inventory with live summary cards.
3. Open **Monitored Endpoints** and inspect Payments API.
4. Leave the worker running so new one-minute buckets appear.
5. After enough contiguous history is present, open **Traffic Forecast**, train Payments API, and review the 30-minute prediction.
6. Open **Anomaly History** and **Model Management** to inspect detections, versions, and evaluation metrics.
7. Use the UTC date filters to change the dashboard window.

Seeded demo endpoints:

| Name | Id |
| --- | --- |
| Payments API | `11111111-1111-1111-1111-111111111111` |
| Orders API | `22222222-2222-2222-2222-222222222222` |
| Inventory API | `33333333-3333-3333-3333-333333333333` |

Forecast training needs at least 150 contiguous one-minute observations. The local start script sets the worker catch-up window to 180 minutes so a fresh demo can collect that history.

## Tests

```powershell
cd backend
dotnet test PulseWatch.sln
cd ../frontend/pulsewatch-web
npx ng test --watch=false
```

Quality notes from the latest review: [docs/QUALITY_REVIEW.md](docs/QUALITY_REVIEW.md)

## Future enhancements

- Authentication and authorization
- Real HTTP probes against registered endpoints
- Traffic anomaly detection
- Alert notifications
- Hostname resolution during URL validation
- Runtime forecast scoring from reloaded model artifacts
- Broader HTTP integration tests for metrics, forecasts, and model management

## Documentation

- [Project specification](docs/PROJECT_SPEC.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Database design](docs/DATABASE_DESIGN.md)
- [API documentation](docs/API_DOCUMENTATION.md)
- [ML documentation](docs/ML_DOCUMENTATION.md)
- [Deployment](docs/DEPLOYMENT.md)
