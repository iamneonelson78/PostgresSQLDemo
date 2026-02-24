# PostgresSQLDemo

Simple .NET Aspire sample that runs:
- `PostgresSQLDemo.Api` (Minimal API + Scalar)
- PostgreSQL in Docker
- pgAdmin in Docker
- Aspire dashboard + orchestration through `PostgresSQLDemo.AppHost`

## Project structure
- `PostgresSQLDemo.AppHost` - orchestrates services/resources
- `PostgresSQLDemo.Api` - CRUD API for `jobs`
- `PostgresSQLDemo.ServiceDefaults` - shared telemetry/discovery defaults

## Prerequisites
- .NET SDK 10+
- Docker Desktop running
- VS Code
- pgAdmin (optional)

## How to build and run (project usage)
From the repository root in VS Code terminal:

```powershell
cd .\PostgresSQLDemo
dotnet restore
dotnet build PostgresSQLDemo.sln
dotnet run --project .\PostgresSQLDemo.AppHost
```

When running, Aspire starts API + PostgreSQL + dashboard.

## How to use the API
Open the API from Aspire dashboard, then go to `/scalar/v1`.

Available endpoints:
- `GET /jobs`
- `GET /jobs/{id}`
- `GET /jobs/search?skill=.NET`
- `GET /jobs/search?department=Platform`
- `GET /jobs/search?skill=.NET&department=Platform`
- `POST /jobs`
- `PUT /jobs/{id}`
- `DELETE /jobs/{id}`

Sample `POST /jobs` request:

```json
{
  "jobTitle": "Backend Engineer",
  "country": "Canada",
  "rate": 72.5,
  "details": {
    "department": "Platform",
    "skills": [".NET", "PostgreSQL"],
    "remote": true
  }
}
```

## Database seed behavior
At startup, API seed logic:
- creates table `jobs` if it does not exist
- inserts seed rows only when the table is empty

Schema columns:
- `id`
- `jobtitle`
- `country`
- `rate`
- `details` (JSONB)

## pgAdmin connection (project usage)
Keep AppHost running, then connect with:
- Host: `localhost`
- Port: `5432`
- Maintenance DB: `postgres`
- Username: `postgres`
- Password: value from `Parameters:postgres-password`

Get password:

```powershell
dotnet user-secrets list --project .\PostgresSQLDemo.AppHost
```

Quick connectivity check:

```powershell
Test-NetConnection -ComputerName localhost -Port 5432
```

pgAdmin is also started by AppHost and exposed on port `5050`.

## NuGet packages used

### `PostgresSQLDemo.AppHost`
- `Aspire.Hosting.PostgreSQL` (13.1.0)

### `PostgresSQLDemo.Api`
- `Microsoft.AspNetCore.OpenApi` (10.0.2)
- `Npgsql` (10.0.1)
- `Scalar.AspNetCore` (2.4.13)

### `PostgresSQLDemo.ServiceDefaults`
- `Microsoft.Extensions.Http.Resilience` (10.1.0)
- `Microsoft.Extensions.ServiceDiscovery` (10.1.0)
- `OpenTelemetry.Exporter.OpenTelemetryProtocol` (1.14.0)
- `OpenTelemetry.Extensions.Hosting` (1.14.0)
- `OpenTelemetry.Instrumentation.AspNetCore` (1.14.0)
- `OpenTelemetry.Instrumentation.Http` (1.14.0)
- `OpenTelemetry.Instrumentation.Runtime` (1.14.0)

## Demo quick start (presentation checklist)
Use this when presenting:

1. Run:

```powershell
cd .\PostgresSQLDemo
dotnet run --project .\PostgresSQLDemo.AppHost
```

2. Open Aspire dashboard and show `api` + `postgres` running.
3. Open API `/scalar/v1`, run `GET /jobs`, then `POST /jobs`, then `GET /jobs`.
4. Open pgAdmin and show the same row in table `jobs`.

## Demo queries (copy/paste)
Use these in Scalar after the app starts:

- `GET /jobs/search?skill=.NET`
- `GET /jobs/search?department=Platform`
- `GET /jobs/search?skill=PostgreSQL&department=Platform`

## SQL demo scripts (DDL + DML)
Ready-to-run scripts are included:

- `sql/demo_ddl.sql`
- `sql/demo_dml.sql`
- `sql/demo_queries_readonly.sql`

These scripts create and populate a complete `industry` schema (`sectors`, `companies`, `products`, `sales`) with constraints, indexes, triggers, and demo analytics queries.

Run with `psql`:

```powershell
psql -h localhost -p 5432 -U postgres -d postgres -f .\sql\demo_ddl.sql
psql -h localhost -p 5432 -U postgres -d postgres -f .\sql\demo_dml.sql
psql -h localhost -p 5432 -U postgres -d postgres -f .\sql\demo_queries_readonly.sql
```

## Stop
Press `Ctrl+C` in the AppHost terminal.
