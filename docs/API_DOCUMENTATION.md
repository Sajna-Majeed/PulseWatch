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

Endpoint, metric, anomaly, forecast, and model-management routes will be added with their modules.
