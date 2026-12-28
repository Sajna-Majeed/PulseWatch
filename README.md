# PulseWatch

Intelligent API monitoring and predictive analytics.

PulseWatch helps developers and small engineering teams understand API health, detect performance anomalies with ML.NET, and forecast traffic from historical telemetry.

## Technology stack

- Backend: .NET 10, ASP.NET Core Web API, Dapper, SQL Server, Serilog, Swagger
- Frontend: Angular 21, TypeScript, Angular Material, HttpClient
- Machine learning: ML.NET, added in the ML modules
- Testing: xUnit

## Repository structure

```
PulseWatch/
├── backend/
│   ├── PulseWatch.sln
│   ├── src/
│   └── tests/
├── frontend/pulsewatch-web/
├── database/
├── docs/
├── sample-data/
├── .gitignore
└── README.md
```

## Repository layout

| Path | Contents |
| --- | --- |
| `backend/` | .NET 10 modular monolith, worker, and tests |
| `frontend/pulsewatch-web/` | Angular 21 dashboard |
| `database/` | Version-controlled SQL Server scripts |
| `docs/` | Specification, architecture, API, and ML notes |
| `sample-data/` | Reserved for deterministic sample datasets |

## Prerequisites

- .NET 10 SDK
- Node.js 20+ and npm
- Angular CLI 21
- SQL Server
- `sqlcmd`

## Database

From the repository root:

```powershell
powershell -File database/schema/apply-schema.ps1 -Server ".\SQLEXPRESS" -User "sa" -Password "<password>"
```

Windows authentication is also supported when the login can create and alter the `PulseWatch` database:

```powershell
powershell -File database/schema/apply-schema.ps1 -Server ".\SQLEXPRESS"
```

The API reads `ConnectionStrings:PulseWatch` from configuration. Development currently targets the `PulseWatch` database on `.\SQLEXPRESS`. Override it with the `ConnectionStrings__PulseWatch` environment variable when needed.

In VS Code, open `backend` or `backend/src/PulseWatch.API` and run **PulseWatch.API** from Run and Debug. Open `frontend/pulsewatch-web` and run **ng serve**.

## Backend

```powershell
cd backend
dotnet restore PulseWatch.sln
dotnet build PulseWatch.sln
dotnet test PulseWatch.sln
dotnet run --project src/PulseWatch.API --launch-profile http
```

- API: [http://localhost:5080](http://localhost:5080)
- Swagger: [http://localhost:5080/swagger](http://localhost:5080/swagger)
- Health: [http://localhost:5080/api/health](http://localhost:5080/api/health)

Worker:

```powershell
dotnet run --project src/PulseWatch.Worker
```

## Frontend

```powershell
cd frontend/pulsewatch-web
npm install
npm start
```

Dashboard: [http://localhost:4200](http://localhost:4200)

## Current status

The solution structure, configuration, schema, persistence layer, health API, endpoint management APIs, telemetry simulation, response-time SSA spike detection, traffic SSA forecasting, background model management, historical metrics retrieval, and Angular dashboard with live API filters are in place.

See [docs/PROJECT_SPEC.md](docs/PROJECT_SPEC.md) and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
