# PulseWatch Project Specification

PulseWatch is an intelligent API monitoring and predictive analytics platform. It monitors API performance, collects telemetry, detects abnormal behaviour with ML.NET, and forecasts future traffic patterns.

This repository is an independent portfolio project demonstrating professional software engineering and practical machine-learning integration in the .NET ecosystem.

## Business problem

Traditional API monitoring often depends on manually configured thresholds, such as:

- Alert when response time exceeds 1000 ms.
- Alert when HTTP errors exceed 5%.
- Alert when traffic exceeds a predefined limit.

Those rules can miss unusual behaviour that remains below a fixed threshold. PulseWatch learns historical API behaviour and identifies deviations using ML.NET. It also forecasts future request volume from historical time-series data.

## Primary objectives

1. Monitor multiple API endpoints.
2. Collect and aggregate API performance metrics.
3. Store historical telemetry in SQL Server.
4. Detect response-time and traffic anomalies using ML.NET.
5. Forecast future API traffic using ML.NET SSA forecasting.
6. Present monitoring information through an Angular dashboard.
7. Maintain model versions and evaluation information.
8. Provide a clean, maintainable, and testable software architecture.

## Technology stack

### Backend

- .NET 10
- ASP.NET Core Web API
- C#
- Dapper
- SQL Server
- REST
- Swagger / OpenAPI
- Serilog
- Dependency injection
- Background / hosted services

### Machine learning

- ML.NET
- Microsoft.ML
- Microsoft.ML.TimeSeries
- SSA-based time-series forecasting
- SSA-based spike and change-point detection
- Model evaluation and persistence

### Frontend

- Angular 21
- TypeScript
- Angular Material
- Reactive Forms
- HttpClient
- Chart.js with ng2-charts

### Testing

- xUnit
- Unit, integration, and ML behaviour tests

## Product modules

| Module | Purpose |
| --- | --- |
| A. Endpoint management | Register, edit, enable, disable, and remove monitored APIs |
| B. Telemetry collection | Persist one-minute metric buckets from a configurable simulator |
| C. Anomaly detection | SSA spike detection for response time and traffic |
| D. Traffic forecasting | 30-minute request-volume forecasts at one-minute intervals |
| E. Dashboard and analytics | Health summary, history, anomalies, and forecasts |
| F. Model management | Training history, evaluation metrics, and active model status |

## MVP scope

1. Endpoint registration
2. Simulated telemetry generation
3. Metrics persistence
4. Historical metrics retrieval
5. ML.NET response-time anomaly detection
6. ML.NET traffic forecasting
7. Dashboard visualizations
8. Model training and evaluation history
9. Testing and documentation

Real HTTP probing, authentication, notifications, and distributed tracing are secondary enhancements.

## Current status

Endpoint management, telemetry, anomaly detection, forecasting, model management, metrics retrieval, and the Angular dashboard with live API data are in place.
