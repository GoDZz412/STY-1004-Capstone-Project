# IoTPlatform: Current Code Structure (Phase 2)

> **Live document** (`docs/PROJECT_STRUCTURE.md`): update it whenever the code structure changes.
> Snapshot: 2026-12-15 · `Development` (B07, B01, B02, G01, G02, N01, N02, B03, G03, N03) + B04 (UTC dates + maintenance page) + G05 (web container in Docker Compose) + G07 (Web image publish restores with the Razor files). Prepared by Billy (Member C); G03, G05 and G07 added by Gabriel (Member A).
> `dotnet build`: 0 warnings · `dotnet test`: **301/301 passing** (244 unit + 57 integration).
> Phase 2 contract (routes, ports, config keys, who edits what): **`shared/Phase-2/CONTRACT.md`**. Tasks: the team board. Rules: the board's team rules.

## Branches

| Branch | Role |
|---|---|
| `main` | Only Billy merges `Development` into it, after each phase's integration check |
| `Development` | Every PR targets this branch |
| `Billy-Dev` · `Gabriel-Dev` · `Neel-Dev` | Personal branches (C · A · B); `git merge origin/Development` before each card |

## File tree

```
docker-compose.yml               (C, B02) db (SQL Server 2022, dev-only SA default, healthcheck, volume mssql-data, no published port)
                                 + api (8080, waits for db healthy, MigrateOnStartup=true)
                                 + web (G, G05) container port 8080 published as 8081, Api__BaseUrl=http://api:8080, depends_on api
.dockerignore                    (C, B02) bin/obj, .git, docs, blueprint, tests, global.json (SDK images are 10.0.1xx; global.json pins 10.0.401)
blueprint/
└── erd.mmd                      (C) Mermaid ERD, 4 tables; re-checked against the migration in C4
src/
├── IoTPlatform.Domain/                        no packages, no references
│   ├── Common/                                           (A)
│   │   ├── Entity.cs            abstract; Guid Id (protected set); equality by Id + type; ctor(Guid id) rejects Guid.Empty
│   │   └── Guard.cs             internal; RequiredText / NotEmpty / NotInFuture / Defined / Required → DomainValidationException
│   ├── Enums/                   AlertSeverity, ComparisonOperator, DeviceStatus, DeviceType, MaintenanceType, MetricType   (A)
│   ├── Exceptions/              DomainException (abstract base)                                                            (A)
│   │                            DomainValidationException(message), InvalidOperatingRangeException(message)
│   │                            InvalidSerialNumberException(attemptedValue), InvalidStatusTransitionException(from, to)
│   │                            DeviceDecommissionedException(deviceId)
│   ├── Entities/
│   │   ├── DeviceAsset.cs       (A) aggregate root. ctor(serial, name, type, location, range, installedOnUtc) → Provisioned;
│   │   │                        NameMaxLength = 100, LocationMaxLength = 150; static AllowedTransitions / CanTransition;
│   │   │                        ChangeStatus + Activate / StartMaintenance / CompleteMaintenance / Decommission;
│   │   │                        Rename / Relocate / UpdateOperatingRange; private EnsureNotDecommissioned();
│   │   │                        _alertRules / _maintenanceLogs → AlertRules / MaintenanceLogs (read-only);
│   │   │                        AddAlertRule (B) and LogMaintenance (C): refuse on a decommissioned device
│   │   ├── TelemetryMetric.cs   (B) ctor(deviceAssetId, metricType, value, unit, recordedAtUtc); UnitMaxLength = 20; AllowedClockSkew = 5 min
│   │   ├── AlertRule.cs         (B) ctor(deviceAssetId, name, metricType, @operator, threshold, severity); NameMaxLength = 100;
│   │   │                        Enable / Disable / IsTriggeredBy(metric)
│   │   └── MaintenanceLog.cs    (C) ctor(deviceAssetId, maintenanceType, technician, description, performedOnUtc); immutable;
│   │                            TechnicianMaxLength = 100, DescriptionMaxLength = 1000; date not in future
│   └── ValueObjects/                                     (A)
│       ├── SerialNumber.cs      sealed record; Create(string?) / TryCreate; Pattern, MaxLength = 11; trims + upper-cases
│       └── OperatingRange.cs    sealed record; ctor(min, max, unit); Min >= 0, Max > Min; UnitMaxLength = 20; Contains (inclusive)
├── IoTPlatform.Application/                   → Domain
│   ├── Abstractions/Repositories/
│   │   ├── IUnitOfWork.cs                    (C) SaveChangesAsync(CancellationToken)
│   │   ├── IDeviceAssetRepository.cs         (A) GetByIdAsync (+ both lists), GetBySerialNumberAsync, ListAsync, ListByStatusAsync,
│   │   │                                         ExistsBySerialNumberAsync, AddAsync, Update, Remove
│   │   ├── IAlertRuleRepository.cs           (B) GetByIdAsync, GetForDeviceAsync, GetEnabledForMetricAsync
│   │   ├── ITelemetryMetricRepository.cs     (B) AddAsync, AddRangeAsync, GetForDeviceAsync(from, to), GetLatestAsync
│   │   └── IMaintenanceLogRepository.cs      (C) GetByIdAsync, GetForDeviceAsync (newest first)
│   ├── DTOs/                                 <Entity>Dto + <Entity>Mappings.ToDto() for all 4 entities (A, B, C)
│   ├── Exceptions/                           NotFoundException, ConflictException   (G01)
│   ├── Services/                             IDeviceAssetService + DeviceAssetService (A, G01) · ITelemetryService, IAlertRuleService (B, N01) ·
│   │                                         IMaintenanceService (C, B07) + MaintenanceService (C, B03)
│   └── DependencyInjection.cs                AddApplication(): one AddScoped line per service owner
├── IoTPlatform.Infrastructure/                → Application, Domain · EF Core 10.0.14
│   ├── Persistence/
│   │   ├── Configurations/
│   │   │   ├── PersistenceConstants.cs           (C) EnumMaxLength = 30 (internal)
│   │   │   ├── DeviceAssetConfiguration.cs       (A) unique serial, owned OperatingRange → OperatingMin/Max/Unit, 2 CAST checks, Status index
│   │   │   ├── AlertRuleConfiguration.cs         (B) FK Cascade, index (DeviceAssetId, MetricType)
│   │   │   ├── TelemetryMetricConfiguration.cs   (B) FK Cascade, indexes (DeviceAssetId, RecordedAtUtc) + (DeviceAssetId, MetricType)
│   │   │   └── MaintenanceLogConfiguration.cs    (C) FK Restrict, index (DeviceAssetId, PerformedOnUtc)
│   │   ├── IoTPlatformDbContext.cs               (C) implements IUnitOfWork; DbSets DeviceAssets, MaintenanceLogs, AlertRules, TelemetryMetrics;
│   │   │                                         ConfigureConventions: every DateTime uses UtcDateTimeConverter
│   │   ├── UtcDateTimeConverter.cs               (C, B04) marks dates read from the database as UTC, so the API sends them with Z (no schema change)
│   │   └── DesignTimeDbContextFactory.cs         (C) for dotnet ef; IOTPLATFORM_CONNECTION or LocalDB
│   ├── Repositories/            DeviceAssetRepository (A), AlertRuleRepository + TelemetryMetricRepository (B), MaintenanceLogRepository (C)
│   ├── Persistence/Migrations/  InitialCreate (C)
│   ├── Seeding/                 JsonSeedLoader + Data/*.json (C, A, B)
│   └── DependencyInjection.cs   AddInfrastructure(connectionString) (C)
├── IoTPlatform.Api/                           → Application, Infrastructure · Swashbuckle.AspNetCore 11.0.1   (B07, B01)
│   ├── Program.cs               (C) ConnectionStrings:IoTPlatform → AddInfrastructure + AddApplication + controllers (enums as strings,
│   │                            numbers rejected); ProblemDetails + ApiExceptionHandler; Swagger at /swagger (every environment);
│   │                            GET /health; migrate + seed if Database:MigrateOnStartup; public partial class Program (for WebApplicationFactory)
│   ├── Controllers/MaintenanceController.cs   (C, B03) GET + POST /api/devices/{id}/maintenance (201, Location = list route)
│   ├── Controllers/DevicesController.cs      (G, G03) GET /api/devices?status=, GET /{id} (404 when null), POST (201, Location = /api/devices/{id}), POST /{id}/status (200)
│   ├── Controllers/TelemetryController.cs    (B, N03) GET + POST /api/devices/{id}/telemetry (POST 201, Location = list route)
│   ├── Controllers/AlertRulesController.cs   (B, N03) GET + POST /api/devices/{id}/alert-rules; POST /api/alert-rules/{id}/enable | disable
│   ├── Contracts/LogMaintenanceRequest.cs     (C, B03) POST body: maintenanceType, technician, description, performedOnUtc
│   ├── Contracts/RegisterDeviceRequest.cs     (G, G03) POST body: serialNumber, name, deviceType, location, operatingMin, operatingMax, operatingUnit, installedOnUtc
│   ├── Contracts/ChangeStatusRequest.cs       (G, G03) POST body: status
│   ├── Contracts/RecordTelemetryRequest.cs    (B, N03) POST body: metricType, value, unit, recordedAtUtc
│   ├── Contracts/AddAlertRuleRequest.cs       (B, N03) POST body: name, metricType, operator, threshold, severity
│   ├── Errors/ApiExceptionHandler.cs   (C) exception → status (CONTRACT §4); static Map(exception) → (Status, Title, Detail)
│   ├── Startup/DatabaseStartup.cs      (C) MigrateAndSeedAsync(): MigrateAsync retried 10 × 5 s, then JsonSeedLoader.SeedAsync
│   ├── Dockerfile               (C, B02) sdk:10.0 build → aspnet:10.0 run, non-root, port 8080; context = repo root
│   ├── appsettings.json         LocalDB connection string, Database:MigrateOnStartup = false
│   └── Properties/launchSettings.json   http://localhost:8080
└── IoTPlatform.Web/                           no project references (calls the API over HTTP)   (B07, G02)
    ├── Program.cs               (G) AddApiOptions (Api:BaseUrl, validated on start) + AddApiClient<T>() per client; Server interactivity
    ├── Api/                     (G, G02) how the web app talks to the API
    │   ├── ApiOptions.cs                  Api:BaseUrl (required URL), TimeoutSeconds (default 30)
    │   ├── ApiClientBase.cs               JSON (enums as strings) + GetAsync/PostAsync/PutAsync/DeleteAsync; every failure → ApiException
    │   ├── ApiProblem.cs / ApiException.cs   ProblemDetails (title, status, detail, errors, traceId) or a network failure
    │   ├── ApiServiceCollectionExtensions.cs   AddApiOptions(config), AddApiClient<TClient>()
    │   ├── HealthApiClient.cs             GET /health; the pattern to copy for each Phase 2 client
    │   ├── MaintenanceApiClient.cs        (C, B04) GetForDeviceAsync, LogAsync → /api/devices/{id}/maintenance
    │   └── MaintenanceModels.cs           (C, B04) MaintenanceLogDto, LogMaintenanceRequest, MaintenanceTypes (the 4 types + labels)
    ├── Components/
    │   ├── App, Routes, _Imports            (template; _Imports also imports the Api and Shared namespaces)
    │   ├── Layout/                  MainLayout (shell + design tokens), NavMenu (Overview + Devices placeholder; telemetry/alerts/maintenance are reached from the device page)
    │   ├── Shared/ApiErrorAlert     shows an ApiProblem; every page uses it for API errors
    │   ├── Shared/BackButton        (C, UI pass) button-styled link to the parent page; device details, telemetry, alert rules, maintenance
    │   └── Pages/                   Home (API connection check) + Error + NotFound
    │       └── Maintenance/         (C, B04) /devices/{id}/maintenance: history (newest first) + log form (hidden for a decommissioned device, B06); InteractiveServer
    ├── Dockerfile               (G, G05, G07) sdk:10.0 build → aspnet:10.0 run, non-root, port 8080 (published as 8081 by compose); context = repo root;
    │                            publish has no --no-restore: the SDK adds blazor.web.js only when it sees .razor files (G07)
    ├── appsettings.json         Api:BaseUrl = http://localhost:8080 (Docker: Api__BaseUrl=http://api:8080)
    └── Properties/launchSettings.json   http://localhost:8081
tests/IoTPlatform.IntegrationTests/            → Api · MSTest 4.0.2 · Mvc.Testing 10.0.14 · EF Core Sqlite 10.0.14   (B07)
├── CustomWebApplicationFactory.cs   (B, N02) test server on SQLite in-memory, seeded; one factory per test = fresh database
├── CustomWebApplicationFactoryTests.cs   (B, N02) SQLite in use, 8 seeded devices, GET /health 200
├── ErrorMappingTests.cs  (C, B01) the CONTRACT §4 table via ApiExceptionHandler.Map (no test server)
├── MaintenanceEndpointsTests.cs   (C, B03) GET/POST maintenance: 200, 201 + Location, 400, 404, 409
├── DevicesEndpointsTests.cs   (G, G03) GET list/filter/by id, POST register, POST status: 200, 201 + Location, 400, 404, 409
├── TelemetryEndpointsTests.cs, TelemetryGetEndpointsTests.cs   (B, N03) POST + GET telemetry
├── AlertRuleEndpointsTests.cs   (B, N03) GET/POST alert rules, enable/disable
├── UtcDateSerializationTests.cs   (C, B04) dates from the database come back ending in Z (devices, maintenance)
└── MSTestSettings.cs  (DoNotParallelize: shared test server + database)
tests/IoTPlatform.UnitTests/                   → all 3 projects · MSTest 4.0.2 · EF Core Sqlite 10.0.14 · coverlet.collector 6.0.4
├── Domain/            SerialNumber, OperatingRange, DeviceAsset, Entity (A) · TelemetryMetric, AlertRule, DeviceAssetAlertRule (B) ·
│                      MaintenanceLog, DeviceAssetMaintenance (C)   (all *Tests)
├── Application/       DeviceAssetMappingsTests, DeviceAssetServiceTests (A) · AlertRule/TelemetryMetricMappingsTests (B) · MaintenanceLogMappingsTests, MaintenanceServiceTests (C)
├── Infrastructure/    DeviceAssetRepositoryTests (A) · AlertRule/TelemetryMetricRepositoryTests (B) · MaintenanceLogRepositoryTests, SqliteTestDatabaseTests (C)
├── TestHelpers/       SqliteTestDatabase (C) · FakeDeviceAssetRepository, FakeUnitOfWork (A)
└── MSTestSettings.cs  (method-level parallel tests)
```

## Rules for everyone

- Throw only domain exceptions in Domain. `Guard` is `internal`: usable inside Domain, not from tests or other projects.
- Pass **UTC** times (`DateTime.UtcNow`). `NotInFuture` does not check `DateTimeKind`. Telemetry allows `TelemetryMetric.AllowedClockSkew` (5 min).
- No `Guid? id` constructor parameters: Ids are always generated in the domain.
- Application layer: rules `PHASE_1.md` §4.1, exact signatures §4.2. Children are added **only through `DeviceAsset`**. Saving is `IUnitOfWork`'s job.
- MSTest 4 analyzers: use `Assert.IsEmpty` / `Assert.HasCount`, not `Assert.AreEqual(n, x.Count)` (warning MSTEST0037). PRs need **0 warnings**.
- Repository queries: sort/filter by dates or text, **never by `decimal` columns** (SQLite stores them as text).

- Controllers stay thin and never catch exceptions; the error middleware (B01) maps them (CONTRACT §4).
- Request records in `Api/Contracts`: put `[Required]` on the **constructor parameters** (`[Required] string Name`), never `[property: Required]` (ASP.NET Core throws and the endpoint returns 500). Value types are nullable (`decimal?`, `DateTime?`, enums) so a missing field is a 400.