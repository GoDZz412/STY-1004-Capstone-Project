# STY-1004 Capstone Project — Industrial IoT Asset & Telemetry Platform

An Industrial IoT platform for managing connected industrial devices and their operational data. The platform tracks device assets, telemetry readings, configurable alert rules, and maintenance history.

## Technology Stack

- .NET 10 / ASP.NET Core
- Blazor Server web application
- Entity Framework Core 10
- Microsoft SQL Server 2022
- SQLite in-memory databases for automated tests
- MSTest
- Docker Compose
- Swagger / OpenAPI

## Team

| Member | GitHub username | Role and responsibilities |
|---|---|---|
| Gabriel | [Gab07Con23](https://github.com/Gab07Con23) | Device Asset and domain foundation: entities, value objects, enums, exceptions, and Device Asset functionality. |
| Neel Patel | [neel7473](https://github.com/neel7473) | Telemetry and Alerts: TelemetryMetric, AlertRule, AddAlertRule, telemetry and alert functionality, and System Overview. |
| Billy | [GoDZz412](https://github.com/GoDZz412) | Maintenance and persistence: MaintenanceLog, Unit of Work, database context, migrations, dependency injection, repositories, and seed loading. |

## Prerequisites

### Required software

- Git
- .NET SDK **10.0.401** (pinned in `global.json`)
- Docker Desktop (for Docker setup)
- SQL Server LocalDB (for running without Docker on Windows)

The repository targets .NET 10 (`net10.0`). Restore NuGet packages using `dotnet restore`.

### NuGet package versions

| Package | Version |
|---|---:|
| Microsoft.EntityFrameworkCore.Design | 10.0.14 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.14 |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.14 |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.14 |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.14 |
| System.Security.Cryptography.Pkcs | 10.0.14 |
| MSTest | 4.0.2 |
| coverlet.collector | 6.0.4 |
| Swashbuckle.AspNetCore | 11.0.1 |

NuGet restores the packages automatically. No manual package installation is required.

## Run with Docker

Make sure Docker Desktop is running. Open a terminal in the repository root and run:

```powershell
docker compose up --build
```

The current Docker Compose configuration starts all three services:

- SQL Server 2022 (`db`)
- ASP.NET Core API (`api`)
- Blazor Web app (`web`)

The API waits for the database health check before starting. Database migrations and sample-data seeding run automatically in Docker.

### URLs

| Service | URL |
|---|---|
| API | http://localhost:8080 |
| Swagger UI | http://localhost:8080/swagger |
| API health check | http://localhost:8080/health |
| Blazor Web app | http://localhost:8081 |

The Blazor Web app starts automatically with Docker Compose. No separate terminal or `dotnet run` command is required.

### Stop and reset Docker

Stop the containers:

```powershell
docker compose down
```

To remove the database volume and start with an empty database:

```powershell
docker compose down -v
```

The `-v` option deletes the persisted Docker database data. The next startup creates and seeds the database again.

### Database password

The Compose file contains a development-only default SQL Server password. To use your own password, set `MSSQL_SA_PASSWORD` in your shell or in a `.env` file beside `docker-compose.yml`. Never commit real credentials or secrets.

## Run without Docker

This setup uses SQL Server LocalDB by default. Make sure LocalDB is installed and available.

### 1. Restore packages

From the repository root:

```powershell
dotnet restore
```

### 2. Apply database migrations

The default local connection string points to:

`(localdb)\MSSQLLocalDB`

The database name is `IoTPlatformDb`.

Install the Entity Framework Core CLI tool (once):

```powershell
dotnet tool install --global dotnet-ef --version 10.0.14
```

Apply the existing migrations:

```powershell
dotnet ef database update --project src/IoTPlatform.Infrastructure
```

Only the designated migration owner should create new migrations.

If you use a different SQL Server instance, set the `IOTPLATFORM_CONNECTION` environment variable on your machine. Do not commit personal connection strings or passwords.

### 3. Start the API

In one terminal:

```powershell
dotnet run --project src/IoTPlatform.Api
```

The API runs at http://localhost:8080.

Swagger is available at http://localhost:8080/swagger.

The API uses `Database:MigrateOnStartup=false` locally. Apply migrations before starting it.

### 4. Start the Blazor Web app

In a second terminal:

```powershell
dotnet run --project src/IoTPlatform.Web
```

Open http://localhost:8081.

The Web app communicates with the API using `Api:BaseUrl`, configured as `http://localhost:8080` in `src/IoTPlatform.Web/appsettings.json`.

## Run the tests

The solution includes unit tests and integration tests. Both test projects use SQLite in-memory databases, so a SQL Server database is not required to run the automated tests.

Run all tests from the repository root:

```powershell
dotnet test IoTPlatform.slnx
```

To build the complete solution:

```powershell
dotnet build IoTPlatform.slnx
```

To run only the unit tests:

```powershell
dotnet test tests/IoTPlatform.UnitTests/IoTPlatform.UnitTests.csproj
```

To run only the integration tests:

```powershell
dotnet test tests/IoTPlatform.IntegrationTests/IoTPlatform.IntegrationTests.csproj
```

## Project Structure

```text
STY-1004-Capstone-Project/
├── src/
│   ├── IoTPlatform.Api/
│   ├── IoTPlatform.Application/
│   ├── IoTPlatform.Domain/
│   ├── IoTPlatform.Infrastructure/
│   └── IoTPlatform.Web/
├── tests/
│   ├── IoTPlatform.IntegrationTests/
│   └── IoTPlatform.UnitTests/
├── docs/
├── docker-compose.yml
├── global.json
├── IoTPlatform.slnx
└── README.md
```

## Useful URLs

- Web application: http://localhost:8081
- API: http://localhost:8080
- Swagger: http://localhost:8080/swagger
- Health check: http://localhost:8080/health

