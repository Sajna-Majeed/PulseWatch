# Architecture

PulseWatch is a modular monolith. The MVP does not use microservices.

## Repository layout

```
PulseWatch/
├── backend/
│   ├── PulseWatch.sln
│   ├── src/
│   │   ├── PulseWatch.API
│   │   ├── PulseWatch.Application
│   │   ├── PulseWatch.Domain
│   │   ├── PulseWatch.Infrastructure
│   │   ├── PulseWatch.ML
│   │   └── PulseWatch.Worker
│   └── tests/
├── frontend/pulsewatch-web
├── database/
├── deploy/
├── scripts/
├── docs/
└── sample-data/
```

## Projects

| Project | Responsibility |
| --- | --- |
| PulseWatch.Domain | Core entities and domain rules. No infrastructure, API, or ML dependencies. |
| PulseWatch.Application | Use cases, DTOs, service interfaces, and workflows. Depends on Domain only. |
| PulseWatch.Infrastructure | Dapper persistence and external integration. Depends on Application and Domain. |
| PulseWatch.ML | Training, prediction, and evaluation. Depends on Application and Domain. |
| PulseWatch.API | REST endpoints, middleware, and composition root. |
| PulseWatch.Worker | Background telemetry generation, collection, and processing. |

## Dependency rules

```
Domain
  ↑
Application
  ↑
Infrastructure    ML
  ↑               ↑
API / Worker
```

- Controllers do not contain business logic or SQL.
- Application depends on interfaces, not concrete infrastructure or ML types.
- ML training logic stays separate from prediction logic.
- Trained model files are stored outside the public web root.
- Public API responses never expose internal model file paths.

## Runtime composition

```mermaid
flowchart TB
    subgraph Client
        Angular[Angular 21 dashboard]
    end

    subgraph Processes
        Api[PulseWatch.API]
        Worker[PulseWatch.Worker]
    end

    subgraph Data
        Sql[(SQL Server PulseWatch)]
        Artifacts[Model artifact storage]
    end

    Angular -->|REST /api| Api
    Api --> Sql
    Worker --> Sql
    Api --> Artifacts
    Worker --> Artifacts
    Worker -->|simulated one-minute buckets| Sql
```

- **API** hosts REST endpoints, Swagger, Serilog, CORS, health checks, and a model-training poller.
- **Worker** is a separate process for telemetry simulation, anomaly processing, and background ML training.
- **SQL Server** stores endpoints, metric buckets, model runs, anomalies, and forecasts.
- **Angular** consumes the REST API. Local development uses `http://localhost:5080`. Container deployment can serve the UI and proxy `/api` from the same origin.
- The dashboard reads metrics, anomalies, forecasts, and model history through typed Angular services.
- Dashboard charts use the selected UTC window and endpoint, omit missing minutes, and label historical metrics separately from model predictions and detected anomalies.

## Deployment topology

Local Windows deployment runs SQL Server, the API, the worker, and `ng serve` as separate processes. Configuration comes from `appsettings`, optional gitignored local files, and environment variables.

Optional container deployment uses:

- SQL Server for persistence
- A one-shot schema initializer
- The API container
- The worker container
- An nginx container for the Angular production build
- A shared volume for ML model artifacts

See [DEPLOYMENT.md](DEPLOYMENT.md).

## Cross-cutting concerns

- Structured logging with Serilog
- Consistent `ApiResponse<T>` envelopes
- UTC timestamps
- Configuration through `appsettings` and environment variables
- Cancellation tokens on asynchronous operations
- Parameterized SQL through Dapper repositories in Infrastructure
- Application services depend on repository and unit-of-work interfaces
- Registered monitoring URLs are limited to HTTP/HTTPS and blocked from localhost and private network targets
- Telemetry ingestion accepts validated one-minute observations from the simulator or a future monitoring probe
- The worker generates deterministic simulated metrics and skips buckets that already exist
- Response-time anomaly detection uses ML.NET SSA spike detection behind an application interface
- Traffic forecasting uses ML.NET SSA forecasting behind an application interface
- Model artifacts stay outside the public web root and public responses omit their paths
- Training jobs are stored as pending model runs and processed in the background
- A model becomes active only after training succeeds and its versioned artifact can be loaded
- Secrets and production credentials stay out of source control
