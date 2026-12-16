# Phase 2 contract (B07)

> Fixed at the kick-off (card **B07**, Billy, 2026-12-10). Everyone codes against these names, so nobody waits for a teammate's
> unfinished card (team rule 6). To change anything here, raise it on the board first. Billy updates this file and tells the team.
> Also attached to the B07 card as its handoff.

## 1. Projects

| Project | What it is | References |
|---|---|---|
| `src/IoTPlatform.Api` | ASP.NET Core Web API (controllers) | Application, Infrastructure |
| `src/IoTPlatform.Web` | Blazor Web App, **Server** interactivity | nothing: it calls the API over HTTP only |
| `tests/IoTPlatform.IntegrationTests` | MSTest + `WebApplicationFactory<Program>` + EF SQLite (packages already added) | Api |

What's already in place after B07:
- **Api:** `Program.cs` reads `ConnectionStrings:IoTPlatform`, calls `AddInfrastructure` + `AddApplication` + `AddControllers`,
  maps `GET /health` (200 `Healthy`), and ends with `public partial class Program;`. No controllers yet.
- **Api after B01:** Swagger at `/swagger`, enums as strings (numbers rejected), the §4 error mapping (`Errors/ApiExceptionHandler`),
  and migrate + seed on startup when `Database:MigrateOnStartup` is true (`Startup/DatabaseStartup`, retries 10 × 5 s).
- **Web:** the empty Blazor template (Home page, layout) with `Api:BaseUrl` in `appsettings.json`.
- **Web after G02:** sidebar layout + nav, `Api/` (`ApiClientBase`, `AddApiClient<T>()`, `ApiProblem`/`ApiException`, `HealthApiClient`),
  the shared `<ApiErrorAlert>` component, and an Overview page on `/` that checks the API's `/health` (details in §6).
- **IntegrationTests:** `ErrorMappingTests` (B01, no test server). Tests run one at a time (`[assembly: DoNotParallelize]`).
- **IntegrationTests after N02:** `CustomWebApplicationFactory` (SQLite in-memory, schema created and JSON seed loaded, `Database:MigrateOnStartup=false`)
  and `CustomWebApplicationFactoryTests`. Create **one factory per test** (`using var factory = new CustomWebApplicationFactory();`) so each test gets a fresh seeded database.
- **Application:** `IMaintenanceService` (B03 implements it), plus the interfaces from G01 and N01.
- **After B03:** `MaintenanceService` (registered in `AddApplication`), `MaintenanceController` + `Contracts/LogMaintenanceRequest`, `MaintenanceEndpointsTests`.

## 2. Ports, URLs and config keys

| What | Local (`dotnet run`) | Docker Compose |
|---|---|---|
| API | `http://localhost:8080` (Swagger: `/swagger`, from B01) | service `api`, port 8080, published as 8080 |
| UI | `http://localhost:8081` | service `web`, port 8080 in the container, published as **8081** |
| SQL Server | your LocalDB | service `db` (`mcr.microsoft.com/mssql/server:2022-latest`) |

HTTP only (no HTTPS) for both apps.

| Key | Used by | Default (`appsettings.json`) | Docker (env var) |
|---|---|---|---|
| `ConnectionStrings:IoTPlatform` | Api | LocalDB `IoTPlatformDb` (no password) | `ConnectionStrings__IoTPlatform` (points at `db`) |
| `Database:MigrateOnStartup` | Api (B01) | `false` | `Database__MigrateOnStartup=true` |
| `Api:BaseUrl` | Web (G02) | `http://localhost:8080` | `Api__BaseUrl=http://api:8080` |

The integration-test factory (N02) sets `Database:MigrateOnStartup=false` and replaces the SQL Server DbContext with SQLite in-memory.

## 3. API routes

JSON uses camelCase. **Enums are sent and returned as strings** (e.g. `"Pump"`, `"Active"`; B01 sets this up). Times are UTC (ISO 8601 with `Z`).
Responses are the existing DTOs (`DeviceAssetDto`, `TelemetryMetricDto`, `TelemetryRecordResultDto`, `AlertRuleDto`, `MaintenanceLogDto`).
Request bodies are records in `Api/Contracts/`, one file per request, written by the controller's owner.

| Owner | Method + route | Body | Success | Errors |
|---|---|---|---|---|
| Billy (B01) | `GET /health` | | 200 | |
| Gabriel (G03) | `GET /api/devices?status={DeviceStatus}` (status optional) | | 200 `DeviceAssetDto[]` | 400 bad status |
| Gabriel (G03) | `GET /api/devices/{id}` | | 200 `DeviceAssetDto` | 404 |
| Gabriel (G03) | `POST /api/devices` | `RegisterDeviceRequest(serialNumber, name, deviceType, location, operatingMin, operatingMax, operatingUnit, installedOnUtc)` | 201 + `Location: /api/devices/{id}` | 400, 409 duplicate serial |
| Gabriel (G03) | `POST /api/devices/{id}/status` | `ChangeStatusRequest(status)` | 200 `DeviceAssetDto` | 400, 404, 409 forbidden transition |
| Neel (N03) | `POST /api/devices/{id}/telemetry` | `RecordTelemetryRequest(metricType, value, unit, recordedAtUtc)` | 201 `TelemetryRecordResultDto` (the reading + the rules it triggered) | 400, 404, 409 decommissioned (N07) |
| Neel (N03) | `GET /api/devices/{id}/telemetry?from=&to=` (both optional: default last 24 h up to now) | | 200 `TelemetryMetricDto[]` | 400 `from` > `to`, 404 |
| Neel (N03) | `GET /api/devices/{id}/alert-rules` | | 200 `AlertRuleDto[]` | 404 |
| Neel (N03) | `POST /api/devices/{id}/alert-rules` | `AddAlertRuleRequest(name, metricType, operator, threshold, severity)` | 201 `AlertRuleDto` | 400, 404, 409 decommissioned |
| Neel (N03) | `POST /api/alert-rules/{id}/enable` | | 200 `AlertRuleDto` | 404 |
| Neel (N03) | `POST /api/alert-rules/{id}/disable` | | 200 `AlertRuleDto` | 404 |
| Billy (B03) | `GET /api/devices/{id}/maintenance` (newest first) | | 200 `MaintenanceLogDto[]` | 404 |
| Billy (B03) | `POST /api/devices/{id}/maintenance` | `LogMaintenanceRequest(maintenanceType, technician, description, performedOnUtc)` | 201 `MaintenanceLogDto` | 400, 404, 409 decommissioned |

For the 201 responses on nested routes, `Location` points at the list route (e.g. `/api/devices/{id}/maintenance`).

**Decommissioned devices** (changed 2026-12-15 after T02, Billy): a decommissioned device accepts no new alert rules, maintenance logs
**or telemetry readings**. The rule lives in the domain (`DeviceAsset` throws `DeviceDecommissionedException`, which §4 maps to 409);
services only load the device and call the domain. Telemetry was added in N07.

**Controllers stay thin** (team rule 7): call one service method and return its DTO. **Don't catch exceptions in controllers.**
The error middleware (B01) turns them into status codes (§4). A service `GetByIdAsync` that returns `null` → `return NotFound();`.

## 4. Errors → status codes (B01)

Every error body is **ProblemDetails** (`application/problem+json`: `type`, `title`, `status`, `detail`).

| Thrown | Status |
|---|---|
| `DomainValidationException`, `InvalidSerialNumberException`, `InvalidOperatingRangeException` | **400** |
| Bad JSON, missing field or unknown enum value (handled automatically by `[ApiController]`) | **400** |
| `NotFoundException` (Application) | **404** |
| `InvalidStatusTransitionException`, `DeviceDecommissionedException`, `ConflictException` (Application) | **409** |
| `DbUpdateException` from the unique serial index (two registrations racing) | **409** |
| anything else | **500** (no internal details in the body) |

## 5. Services (Application/Services)

| Interface | Owner | Methods |
|---|---|---|
| `IDeviceAssetService` | Gabriel (merged, G01) | `RegisterAsync`, `GetByIdAsync`, `ListAsync(status?)`, `ChangeStatusAsync` |
| `ITelemetryService` | Neel (N01, PR #38) | `RecordAsync(...)` → `TelemetryRecordResultDto`, `GetForDeviceAsync(deviceId, fromUtc, toUtc)` |
| `IAlertRuleService` | Neel (N01, PR #38) | `AddAsync`, `GetForDeviceAsync`, `EnableAsync`, `DisableAsync` |
| `IMaintenanceService` | Billy (B03) | `LogAsync(deviceId, maintenanceType, technician, description, performedOnUtc)`, `GetForDeviceAsync(deviceId)` |

Each owner registers their own service on their own line in `Application/DependencyInjection.AddApplication()`.
Unknown device or rule → `NotFoundException`. Business rules stay in the domain.

## 6. UI (Blazor)

| Route | Owner | Page |
|---|---|---|
| `/` | Gabriel (G02) | Overview: API connection check (`/health`) |
| `/devices` | Gabriel (G04) | list with a status filter + register form |
| `/devices/{id:guid}` | Gabriel (G04) | details + allowed status buttons + links to the three pages below |
| `/devices/{id:guid}/telemetry` | Neel (N04) | record a reading (show "alert triggered"), readings table for a time window |
| `/devices/{id:guid}/alert-rules` | Neel (N04) | list, add, enable, disable |
| `/devices/{id:guid}/maintenance` | Billy (B04) | history (newest first) + log form |

- **Files:** pages in `Components/Pages/<Area>/` (`Devices/`, `Telemetry/`, `AlertRules/`, `Maintenance/`). API clients in `Api/`
  (namespace `IoTPlatform.Web.Api`): `DevicesApiClient` (Gabriel), `TelemetryApiClient` + `AlertRulesApiClient` (Neel), `MaintenanceApiClient` (Billy).
  Client-side request/response records sit next to their client (the Web project doesn't reference Application).
- **G02 provides** (changed after G02, PR #45: `Api/` instead of `Services/`, Overview on `/`):
  - **Clients:** inherit `ApiClientBase` (copy `HealthApiClient`), use relative URLs (`"api/devices/{id}/maintenance"`) and its
    `GetAsync` / `PostAsync` / `PutAsync` / `DeleteAsync` helpers. JSON enums are strings, like the API.
  - **Registration:** in `Web/Program.cs`, `builder.Services.AddApiClient<XxxApiClient>();` (base address = `Api:BaseUrl`, validated on start).
    The lines for Neel's and Billy's clients are written but commented out, **each separated by a blank line**, so each owner only
    uncomments their own line and git merges cleanly. Gabriel adds the `DevicesApiClient` line himself.
  - **Errors:** every failed call throws `ApiException`. In a page: `catch (ApiException ex) { _problem = ex.Problem; }` and
    `<ApiErrorAlert Problem="_problem" />`. Don't parse error bodies yourself.
  - **Nav:** Overview + Devices only (Gabriel turns the Devices placeholder into a link in G04). Telemetry, alert rules and maintenance
    have no nav links: they are opened from the device details page.

## 7. Who edits which shared file

| File | Who |
|---|---|
| `Api/Program.cs` | Billy only (B01). Controllers are found automatically, so nobody else needs to touch it. |
| `Application/DependencyInjection.cs` | each owner adds only their own `AddScoped` line |
| `Web/Program.cs` | Gabriel (G02); later each owner uncomments only their own `AddApiClient<...>` line |
| `Web/Components/Layout/NavMenu.razor` | Gabriel only |
| `docker-compose.yml` | Billy (B02), then Gabriel adds the `web` service (G05) |
| Migrations | Billy only (none are expected in Phase 2) |
| `README.md` | Neel (N05); anyone who changes how to run the platform updates it (team rule 2) |

Test files in `tests/IoTPlatform.IntegrationTests`: the factory and `CustomWebApplicationFactoryTests` by Neel (N02); then one file per controller owner
(`DevicesEndpointsTests`, `TelemetryEndpointsTests`, `AlertRuleEndpointsTests`, `MaintenanceEndpointsTests`).
