# Database design

PulseWatch uses SQL Server and Dapper. Schema scripts live in `database/schema`, migrations in `database/migrations`, and development seed data in `database/seed`.

All `DATETIME2` columns store UTC values.

## ER diagram

```mermaid
erDiagram
    MonitoredEndpoint ||--o{ MetricBucket : records
    MonitoredEndpoint ||--o{ ModelRun : trains
    MonitoredEndpoint ||--o{ AnomalyEvent : raises
    MonitoredEndpoint ||--o{ ForecastResult : forecasts
    ModelRun ||--o{ AnomalyEvent : detects
    ModelRun ||--o{ ForecastResult : produces

    MonitoredEndpoint {
        uniqueidentifier Id PK
        nvarchar Name UK
        nvarchar BaseUrl
        varchar HttpMethod
        nvarchar Description
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    MetricBucket {
        bigint Id PK
        uniqueidentifier EndpointId FK
        datetime2 BucketTime
        int RequestCount
        int SuccessCount
        int ErrorCount
        decimal AvgResponseMs
        decimal MaxResponseMs
        decimal P95ResponseMs
        int Http5xxCount
        datetime2 CreatedAt
    }

    ModelRun {
        uniqueidentifier Id PK
        varchar ModelType
        int ModelVersion
        nvarchar ModelPath
        datetime2 TrainingStartedAt
        datetime2 TrainingCompletedAt
        int TrainingRecordCount
        nvarchar EvaluationMetrics
        varchar Status
        bit IsActive
        uniqueidentifier EndpointId FK
        datetime2 CreatedAt
    }

    AnomalyEvent {
        uniqueidentifier Id PK
        uniqueidentifier EndpointId FK
        uniqueidentifier ModelRunId FK
        datetime2 DetectedAt
        datetime2 ObservationTime
        varchar MetricName
        float ObservedValue
        float AnomalyScore
        varchar Severity
        nvarchar Description
        varchar Status
        varchar DetectionSource
        int ModelVersion
    }

    ForecastResult {
        bigint Id PK
        uniqueidentifier EndpointId FK
        uniqueidentifier ModelRunId FK
        datetime2 ForecastTime
        float PredictedRequestCount
        float LowerBound
        float UpperBound
        datetime2 CreatedAt
        int ActualRequestCount
        datetime2 EvaluatedAt
    }
```

## Tables

### MonitoredEndpoint

Registered APIs under observation. `Name` is unique. `IsActive` controls whether monitoring is enabled.

### MetricBucket

One aggregated observation per endpoint per minute. `UQ_MetricBucket_Endpoint_BucketTime` enforces that rule. `BucketTime` must fall on a minute boundary. Missing intervals are not stored as zero-traffic rows.

### ModelRun

Training history and evaluation metadata. `Status` moves from Pending to Training, then Succeeded or Failed. `IsActive` is true for at most one completed model per endpoint and model type. `ModelPath` is an internal storage location and must never be returned by public API responses.

### AnomalyEvent

Detected events. `Status` tracks Open, Acknowledged, or Resolved. `DetectionSource` distinguishes ML detections from threshold alerts. `ModelVersion` records the detector version that produced the event. The unique constraint on endpoint, observation time, metric, and detection source prevents duplicate events.

### ForecastResult

Predicted request counts for future one-minute intervals. Each training run stores one row per forecast minute, including lower and upper prediction bounds when confidence intervals are enabled. `ActualRequestCount` and `EvaluatedAt` are filled when the matching observation becomes available.

## Indexes

| Index | Purpose |
| --- | --- |
| `IX_MetricBucket_Endpoint_BucketTime` | Endpoint history ordered by minute |
| `IX_MetricBucket_BucketTime` | Dashboard range queries across endpoints |
| `IX_ModelRun_Type_Active` | Active model lookup by type |
| `IX_AnomalyEvent_Endpoint_DetectedAt` | Endpoint anomaly history |
| `IX_AnomalyEvent_DetectedAt` | Dashboard anomaly counts by time |
| `IX_ForecastResult_Endpoint_ForecastTime` | Latest forecast retrieval |

## Create the database

From the repository root, using SQL authentication:

```powershell
powershell -File database/schema/apply-schema.ps1 -Server ".\SQLEXPRESS" -User "sa" -Password "<password>"
```

Using Windows authentication:

```powershell
powershell -File database/schema/apply-schema.ps1 -Server ".\SQLEXPRESS"
```

The script creates the database if needed, applies migrations, creates tables, adds query indexes, and loads development seed data. Apply order is listed in `database/migrations/README.md`.

Container deployment applies the same scripts through `deploy/sql-init.sh`.

The API and worker read `ConnectionStrings:PulseWatch`. Override it with `ConnectionStrings__PulseWatch`. Do not commit SQL passwords.

## Conventions

- Primary keys, foreign keys, check constraints, and indexes are defined in `002_create_tables.sql` and later migrations.
- Queries are parameterized and live in Infrastructure repositories.
- Application services depend on repository interfaces, not SQL.
- `ModelPath` stays inside persistence and ML storage. Public contracts must not expose it.
