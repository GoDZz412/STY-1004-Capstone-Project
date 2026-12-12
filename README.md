# STY-1004-Capstone-Project

STY-1004-Software Development / Capstone Project

## Run with Docker

Needs Docker Desktop (running). From the repo root:

```
docker compose up --build
```

* API + Swagger: http://localhost:8080/swagger (health check: http://localhost:8080/health)
* On first start the API creates the SQL Server database and loads the sample data (8 devices). The data is kept between restarts.
* Stop: `Ctrl+C` or `docker compose down`. Start over with an empty database: `docker compose down -v`.
* The SQL Server password in `docker-compose.yml` is a dev-only default. To use your own, set `MSSQL_SA_PASSWORD` (in your shell or in a `.env` file next to `docker-compose.yml`, which git ignores).

## Web app (Blazor Server)

The web app calls the API over HTTP. The API address comes from `Api:BaseUrl` (`appsettings.json` locally, `Api__BaseUrl` in Docker).

Run it locally, with the API and database in Docker. Two terminals, from the repo root:

```
docker compose up --build
```

```
dotnet run --project src/IoTPlatform.Web
```

* Web app: http://localhost:8081. The Overview page shows whether the API answers `/health`.
* If the API is not running, Overview shows "Can't reach the API".

### Adding an API client (Phase 2)

1. Create `XxxApiClient : ApiClientBase` in `src/IoTPlatform.Web/Api/` (copy `HealthApiClient`).
2. In `Program.cs`, uncomment your line (`TelemetryApiClient`, `AlertRulesApiClient`, `MaintenanceApiClient` are already there), or add `builder.Services.AddApiClient<XxxApiClient>();` for a new one.
3. In a page, inject it, call it inside `try`, and on `catch (ApiException ex)` set `_problem = ex.Problem;`, then show it with `<ApiErrorAlert Problem="_problem" />`.