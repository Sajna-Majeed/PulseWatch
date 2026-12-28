# PulseWatch quality review

Date: 2026-12-28

This report covers PROMPT 09. Test results below were produced by executing the listed commands. No result is inferred.

## Build results

| Command | Result |
| --- | --- |
| `dotnet build PulseWatch.sln` | Succeeded. The first run copied with file-lock warnings because a local API process held the default output files. A later rebuild to an alternate artifacts path succeeded with 0 warnings and 0 errors. |
| `npx ng build` | Succeeded. Initial bundle 995.83 kB. |

## Test results

| Suite | Command | Result |
| --- | --- | --- |
| Unit tests | `dotnet test tests/PulseWatch.UnitTests/PulseWatch.UnitTests.csproj` | Passed: 68, Failed: 0 |
| ML tests | `dotnet test tests/PulseWatch.ML.Tests/PulseWatch.ML.Tests.csproj` | Passed: 12, Failed: 0 |
| Integration tests | `dotnet test tests/PulseWatch.IntegrationTests/PulseWatch.IntegrationTests.csproj --artifacts-path <temp>` | Passed: 14, Failed: 0 |
| Angular tests | `npx ng test --watch=false` | Passed: 2, Failed: 0 |

The default integration-test rebuild failed while the local API process locked `PulseWatch.API` output files. The same suite was then executed after building to an alternate artifacts path.

## Issues found

| ID | Severity | Area | Finding |
| --- | --- | --- | --- |
| 1 | High | Security | IPv4-mapped IPv6 hosts such as `[::ffff:10.0.0.8]` were not checked against the IPv4 private-range rules. |
| 2 | Medium | Backend | Cancelled requests could fall through to the generic 500 handler. |
| 3 | Medium | Backend | Request logging ran inside the exception handler, so handled 404 responses were logged as 500. |
| 4 | Medium | Backend | `GET /api/models` returned in 9–17 seconds on some calls, then 42 ms on a later call. Direct SQL for the same two rows completed in 1–135 ms. |
| 5 | Low | Backend | Endpoint search used `LIKE` without escaping `%`, `_`, or `[`. |
| 6 | Low | Database | Dashboard range queries on `MetricBucket.BucketTime` and `AnomalyEvent.DetectedAt` had no dedicated indexes. |
| 7 | Low | Frontend | Unknown routes rendered an empty shell. |
| 8 | Low | Frontend | The endpoint form disabled Save for invalid input but did not show field errors. |
| 9 | Low | Machine learning | SSA forecasting on the noisy holdout series lost to the recent-average baseline. The measured values are genuine, not fabricated. |
| 10 | Low | Machine learning | SSA produced 2 false positives on the gradual-increase series. |

## Fixes applied

- Mapped IPv4-mapped IPv6 addresses back to IPv4 before private, loopback, and metadata checks. Added unit tests for decimal, hex, short, and mapped hosts.
- Re-threw request-aborted cancellations instead of converting them to 500.
- Moved request logging outside exception handling so the logged status matches the response.
- Escaped SQL `LIKE` wildcards in endpoint search.
- Added `IX_MetricBucket_BucketTime` and `IX_AnomalyEvent_DetectedAt`, applied them to the local `PulseWatch` database, and included the migration in `apply-schema.ps1`.
- Added a frontend not-found route and endpoint form validation messages.
- Added an ML test that reloads a saved forecast artifact and checks the first prediction.

## Outstanding issues

- The API has no authentication or authorization. That matches the current MVP scope, but it is not safe for a shared deployment.
- URL validation does not resolve hostnames, so a public name that later resolves to a private address is not blocked. PulseWatch does not currently probe registered URLs.
- Forecast artifacts are persisted and can be reloaded in tests, but runtime forecast reads come from stored SQL rows rather than by scoring a reloaded model.
- Noisy SSA holdout metrics were MAE 16.766 / RMSE 17.695 / MAPE 40.872, versus baseline MAE 5.467 / RMSE 6.186 / MAPE 14.023. Clean seasonal holdout metrics were MAE 0 / RMSE 0 / MAPE 0.
- Isolated and repeated response-time spikes were detected with precision 1.000 and recall 1.000. The normal series produced 0 alerts.
- Integration tests cover health, endpoint CRUD, and persistence. They do not yet cover metrics, anomaly, forecast, or model-management HTTP routes.
- Angular unit tests currently cover app creation and dashboard summary rendering only.
- Traffic anomaly detection is not implemented.
- `/api/models` latency needs a follow-up measurement under a stable API process. The slow calls were observed, but SQL itself was fast and no blocking sessions were present at the later check.

## Review notes

- Dependency injection registers application services as scoped, repositories as scoped, and ML detectors plus the artifact store as singletons.
- Repository SQL uses parameters. The only dynamic SQL fragment is a constant filter clause.
- Controllers accept `CancellationToken` and repositories pass it to Dapper.
- Unexpected API errors return `An unexpected error occurred.` Public model DTOs omit artifact paths.
- Local SQL credentials live in gitignored `appsettings.*.local.json` files. Tracked settings use Windows authentication and contain no password.
- Model artifacts are stored under a rooted path with a traversal guard.
- Live dashboard values matched `/api/metrics/summary`: 3 endpoints, 890 requests, 120.5 ms, 2.25% errors, 0 anomalies.
- Frontend routes for dashboard, endpoints, endpoint details, anomalies, forecasts, models, and unknown paths were opened in the browser. Empty, error, and mobile navigation states were observed.
