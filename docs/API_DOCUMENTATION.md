# API documentation

Base URL (development): `http://localhost:5080`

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

## Current endpoints

### Endpoint management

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

Swagger UI is available in Development at `/swagger`.

Telemetry is collected by the worker through `ITelemetryIngestionService`.

### Anomaly detection

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/anomalies?endpointId=&take=50` | 200 OK |
| POST | `/api/anomalies/detect/{endpointId}` | 200 OK |

`POST /api/anomalies/detect/{endpointId}` loads historical average response times, runs SSA spike detection, persists the model artifact and checkpoint, and stores new anomaly events. The response includes model metadata and counts. It does not include the model file path.

Apply `database/migrations/002_prompt04_anomaly_model_version.sql` before using anomaly persistence on an existing `PulseWatch` database.

### Traffic forecasting

| Method | Route | Success |
| --- | --- | --- |
| POST | `/api/forecasts/train/{endpointId}` | 200 OK |
| GET | `/api/forecasts/{endpointId}` | 200 OK |
| GET | `/api/forecasts/{endpointId}/evaluation` | 200 OK |

`POST /api/forecasts/train/{endpointId}` loads historical request counts, evaluates SSA forecasting on a chronological holdout, trains on the contiguous series, saves the model artifact, and stores 30 one-minute forecasts. The response includes forecasts, prediction intervals when enabled, and evaluation metrics. It does not include the model file path.

`GET /api/forecasts/{endpointId}` returns the latest stored forecast. `GET /api/forecasts/{endpointId}/evaluation` returns MAE, RMSE, MAPE when defined, and the recent-average baseline metrics.

Metric query and remaining model-management routes will be added with their modules.

## Telemetry simulation

Configure the worker `TelemetrySimulation` section:

- `Enabled`
- `RandomSeed`
- `IntervalSeconds`
- `MaxCatchUpMinutes`
- `Scenario`: `Normal`, `TrafficSpike`, `ResponseTimeSpike`, `IncreasedErrorRate`, `GradualDegradation`, `LowTraffic`
- `CycleScenarios` and `ScenarioDurationMinutes`

Each active endpoint receives at most one metric bucket per UTC minute.
