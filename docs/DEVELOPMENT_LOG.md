# Development log

## 2026-12-28 — Foundation

### Inspected

- Existing folders `PulseWatch-API`, `PulseWatch-Db`, and `PulseWatch-UI` contained no application source.
- `PulseWatch-API` is an empty Git repository with remote `Sajna-Majeed/PulseWatch-API`.
- Installed toolchain: .NET SDK 10.0.300, Node.js 24.11.1, Angular CLI 21.2.0, SQL Server 2022 on `localhost`, SQL Server 2025 Express on `localhost\SQLEXPRESS`, and LocalDB.
- The current Windows login can connect to `localhost` and `SQLEXPRESS` but cannot create databases there. LocalDB is used for Development.

### Created

- Modular monolith solution under `backend/`
- Angular 21 application under `frontend/pulsewatch-web`
- Version-controlled SQL schema under `database/`
- Architecture and design documentation under `docs/`

### Foundation capabilities

- Health endpoint with consistent API envelope
- SQL Server connectivity probe
- Serilog configuration for API and Worker
- Domain entities matching the initial schema
- Unit, integration, and ML smoke tests

### Next module

Endpoint management, after approval.

## 2026-12-28 — PROMPT 00 verification

Initialization was already present. This pass inspected the environment, confirmed project references, Swagger, `GET /api/health`, documentation, and builds. No business modules were implemented.

## 2026-12-28 — PROMPT 01 database and persistence

- Aligned table columns with the PROMPT 01 design.
- Added Dapper repositories, a connection factory lease, and transactional unit of work.
- Added development seed data and persistence integration tests.
- Documented the ER diagram and database creation steps.

## 2026-12-28 — PROMPT 02 endpoint management backend

- Added endpoint registration, listing, details, update, enable, disable, and safe delete APIs.
- Validated names, URLs, HTTP methods, duplicates, and blocked unsafe monitoring targets.
- Added paginated listing, unit tests, and API integration tests.
- Telemetry collection was not implemented.

## 2026-12-28 — PROMPT 03 telemetry generation and collection

- Added a deterministic telemetry simulator with configurable scenarios and a random seed.
- Added an ingestion service that validates metric buckets and can accept a future monitoring probe.
- Persisted one-minute aggregates from a hosted worker with restart-safe duplicate handling.
- Added unit and persistence tests for generation, validation, and idempotent inserts.
- Machine learning was not implemented.

## 2026-12-28 — PROMPT 04 response-time anomaly detection

- Added ML.NET SSA spike detection for average response time using `DetectSpikeBySsa`.
- Documented algorithm assumptions, windows, confidence, p-value, and why martingale scoring is not used.
- Persisted fitted transformers, checkpointed detector state, model-run metadata, and anomaly events.
- Added synthetic detection tests and a rolling z-score baseline comparison.
- Traffic anomaly detection and forecasting were not implemented.

## 2026-12-28 — PROMPT 05 traffic forecasting

- Added ML.NET SSA forecasting for one-minute request counts and a 30-minute horizon.
- Made horizon, training window, series length, confidence level, and confidence bounds configurable.
- Evaluated forecasts with a chronological holdout, MAE, RMSE, MAPE, and a recent-average baseline.
- Persisted model artifacts, model-run evaluation metrics, and SQL Server forecast rows.
- Added training, forecast retrieval, and evaluation APIs.
- Traffic anomaly detection was not implemented.

## 2026-12-28 — PROMPT 06 model management

- Added model version history, job status, timestamps, dataset size, and evaluation APIs.
- Moved training to a SQL-backed background queue so HTTP requests return before training finishes.
- Kept one active model per endpoint and model type, and blocked incomplete or failed runs from activation.
- Stored artifacts under versioned filenames and kept those paths out of public responses.
- Added lifecycle and failure tests.

## 2026-12-28 — PROMPT 07 Angular frontend

- Added historical metrics query APIs used by the dashboard and forecast charts.
- Built the Angular 21 monitoring workspace with dashboard, endpoints, anomalies, forecasts, and model management pages.
- Used typed services, reactive forms, reusable cards and tables, and environment-based API configuration.
- Charts distinguish actual request counts from predicted traffic.

## 2026-12-28 — PROMPT 08 dashboard data integration

- Connected dashboard, endpoint details, forecast, anomaly, and model pages to live API responses.
- Added UTC date filters and endpoint filters, and refreshed charts from the returned series.
- Displayed timestamps in UTC and metric units, and left missing averages or error rates blank instead of inventing zeros.
- Broke chart lines across missing historical minutes and labeled historical metrics, model predictions, detected anomalies, and the absence of manual alerts.

## 2026-12-28 — PROMPT 09 testing and quality review

- Built the .NET solution and ran unit, ML, integration, and Angular tests.
- Fixed IPv4-mapped URL blocking, cancelled-request handling, request-log status codes, endpoint search escaping, missing query indexes, unknown frontend routes, and endpoint form errors.
- Recorded measured ML holdout results and remaining gaps in `docs/QUALITY_REVIEW.md`.

## 2026-12-28 — PROMPT 10 portfolio preparation and deployment

- Completed the portfolio README and the specification, architecture, database, API, and ML documents.
- Added environment-based deployment configuration for the Angular frontend, API, worker, SQL Server, and model artifact storage.
- Added a local start script and optional Docker Compose files. Secrets remain in gitignored local files or `.env`.
- Updated telemetry collection so the worker fills missing minutes in the catch-up window, which makes a fresh demo forecastable.
- Verified `scripts/start-local.ps1`: health Healthy, dashboard live, forecasts trained, and screenshots captured under `docs/screenshots`.
- Docker Compose files are included. Docker was not installed on the verification machine, so the local Windows procedure is the executed path.
