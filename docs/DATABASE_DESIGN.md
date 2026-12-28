# Database design

PulseWatch uses SQL Server and Dapper. Schema scripts live in `database/schema`.

## Tables

### MonitoredEndpoint

Registered APIs under observation.

| Column | Type | Notes |
| --- | --- | --- |
| Id | UNIQUEIDENTIFIER | Primary key |
| Name | NVARCHAR(200) | Unique |
| Url | NVARCHAR(2048) | Target URL |
| HttpMethod | VARCHAR(10) | Constrained HTTP verb |
| Description | NVARCHAR(1000) | Optional |
| IsEnabled | BIT | Monitoring flag |
| CreatedAtUtc / UpdatedAtUtc | DATETIME2(3) | UTC |

### MetricBucket

One aggregated observation per endpoint per minute.

| Column | Type | Notes |
| --- | --- | --- |
| Id | BIGINT IDENTITY | Primary key |
| EndpointId | UNIQUEIDENTIFIER | FK to MonitoredEndpoint |
| BucketStartUtc | DATETIME2(0) | Minute boundary, unique with EndpointId |
| RequestCount | INT | Total requests |
| SuccessfulRequestCount | INT | Successful requests |
| FailedRequestCount | INT | Failed requests |
| AverageResponseTimeMs | DECIMAL(12,3) | Mean latency |
| MaxResponseTimeMs | DECIMAL(12,3) | Maximum latency |
| P95ResponseTimeMs | DECIMAL(12,3) | 95th percentile latency |
| Http5xxCount | INT | Server error count |
| CreatedAtUtc | DATETIME2(3) | UTC insert time |

Missing intervals are not stored as zero-traffic rows. Forecasting and analytics must treat absent buckets as missing data.

### ModelRun

Training history and evaluation metadata.

Internal artifact file names may be stored, but public APIs must not return filesystem paths.

### AnomalyEvent

Detected events from ML models or threshold rules. A uniqueness constraint on endpoint, observation timestamp, metric, and detection source prevents duplicate events for the same detection.

### ForecastResult

Predicted request counts for future one-minute intervals, later evaluated against actual observations.

## Conventions

- Primary keys, foreign keys, check constraints, and indexes are defined in `002_create_tables.sql`.
- Queries must be parameterized.
- Generic repository wrappers are avoided unless they clearly reduce duplication.
