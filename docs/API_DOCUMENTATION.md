# API documentation

Base URL (development): `http://localhost:5080`

Container deployment can also expose the API through the frontend origin, for example `http://localhost:8080/api`.

All successful and failed responses use a consistent envelope:

```json
{
  "success": true,
  "data": {},
  "message": null,
  "errors": [],
  "timestampUtc": "2026-12-28T04:00:00Z"
}
```

Swagger UI is available at `/swagger` in Development. Production can enable it with `Swagger__Enabled=true`.

## Health

### GET /api/health

Returns API and database availability.

```json
{
  "success": true,
  "data": {
    "status": "Healthy",
    "api": "Healthy",
    "database": "Healthy",
    "timestampUtc": "2026-12-28T04:00:00Z"
  },
  "message": null,
  "errors": [],
  "timestampUtc": "2026-12-28T04:00:00Z"
}
```

`status` is `Degraded` when SQL Server cannot be reached. The API process itself remains available.

## Endpoint management

| Method | Route | Success |
| --- | --- | --- |
| POST | `/api/endpoints` | 201 Created |
| GET | `/api/endpoints?page=1&pageSize=20&isActive=&search=` | 200 OK |
| GET | `/api/endpoints/{id}` | 200 OK |
| PUT | `/api/endpoints/{id}` | 200 OK |
| POST | `/api/endpoints/{id}/enable` | 200 OK |
| POST | `/api/endpoints/{id}/disable` | 200 OK |
| DELETE | `/api/endpoints/{id}` | 200 OK |

Listing is paginated. `pageSize` cannot exceed 100.

Validation rules:

- Name is required and unique.
- URL must be an absolute `http` or `https` address.
- HTTP method must be one of GET, POST, PUT, PATCH, DELETE, HEAD, or OPTIONS.
- The same URL and HTTP method cannot be registered twice.
- Localhost, loopback, private, link-local, and metadata addresses are rejected so a later monitoring probe cannot be pointed at internal hosts.

Delete is refused with `409 Conflict` when metric, anomaly, forecast, or model rows still reference the endpoint. Disable monitoring in that case.

Common error status codes: `400` validation, `404` missing endpoint, `409` duplicate or unsafe delete.

## Metrics

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/metrics/summary?endpointId=&fromUtc=&toUtc=` | 200 OK |
| GET | `/api/metrics/history?endpointId=&fromUtc=&toUtc=` | 200 OK |

Summary returns total endpoints, active endpoints, total requests, average response time, error percentage, and anomaly count. History returns one-minute request counts, average response time, and error rate. If `endpointId` is omitted, history is aggregated across endpoints. The default window is the last 6 hours, and a requested range cannot exceed 7 days.

Missing minutes are omitted. The API does not invent zero-traffic rows for gaps.

## Anomaly detection

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/anomalies?endpointId=&metric=&severity=&fromUtc=&toUtc=&take=50` | 200 OK |
| POST | `/api/anomalies/detect/{endpointId}` | 200 OK |

`POST /api/anomalies/detect/{endpointId}` loads historical average response times, runs SSA spike detection, persists the model artifact and checkpoint, and stores new anomaly events. The response includes model metadata and counts. It does not include the model file path.

## Traffic forecasting

| Method | Route | Success |
| --- | --- | --- |
| POST | `/api/forecasts/train/{endpointId}` | 202 Accepted |
| GET | `/api/forecasts/{endpointId}` | 200 OK |
| GET | `/api/forecasts/{endpointId}/evaluation` | 200 OK |

`POST /api/forecasts/train/{endpointId}` accepts a background training job and returns `202 Accepted`. The worker or API training processor runs SSA forecasting, saves the model artifact, and stores the 30 one-minute forecasts. Poll `GET /api/models/jobs/{jobId}` for status.

`GET /api/forecasts/{endpointId}` returns the latest stored forecast. `GET /api/forecasts/{endpointId}/evaluation` returns MAE, RMSE, MAPE when defined, and the recent-average baseline metrics.

An open Pending or Training job for the same endpoint and model type returns `409 Conflict`.

## Model management

| Method | Route | Success |
| --- | --- | --- |
| POST | `/api/models/train` | 202 Accepted |
| GET | `/api/models/jobs/{jobId}` | 200 OK |
| GET | `/api/models?modelType=&endpointId=` | 200 OK |
| GET | `/api/models/{modelRunId}` | 200 OK |
| GET | `/api/models/{modelRunId}/evaluation` | 200 OK |

`POST /api/models/train` body:

```json
{
  "endpointId": "11111111-1111-1111-1111-111111111111",
  "modelType": "TrafficForecast"
}
```

`modelType` is `ResponseTimeAnomaly` or `TrafficForecast`. The request creates a pending model version and returns immediately. A background processor claims the job, trains it, and activates it only after the versioned artifact can be loaded. Failed or incomplete jobs stay inactive, so the previous active model remains in use. Responses include version, status, timestamps, dataset size, and evaluation data. They omit artifact paths.

## Telemetry simulation

Telemetry is collected by the worker through `ITelemetryIngestionService`. Configure the worker `TelemetrySimulation` section or the matching environment variables:

- `Enabled`
- `RandomSeed`
- `IntervalSeconds`
- `MaxCatchUpMinutes`
- `Scenario`: `Normal`, `TrafficSpike`, `ResponseTimeSpike`, `IncreasedErrorRate`, `GradualDegradation`, `LowTraffic`
- `CycleScenarios` and `ScenarioDurationMinutes`

Each active endpoint receives at most one metric bucket per UTC minute.

## Configuration

| Setting | Environment variable |
| --- | --- |
| SQL connection | `ConnectionStrings__PulseWatch` |
| CORS origins | `Cors__AllowedOrigins__0` |
| Model storage | `ModelStorage__RootPath` |
| Swagger | `Swagger__Enabled` |
