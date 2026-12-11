# IoTPlatform: Current Code Structure (Phase 1)

> **Live document** (`docs/PROJECT_STRUCTURE.md`): update it whenever the code structure changes.
> Snapshot: 2026-11-06 · `main` = `0c38520` (Phase 1 closed: all code + blueprint PDF merged, PR #35 last). Prepared by Billy (Member C).
> `dotnet build`: 0 warnings · `dotnet test`: **209/209 passing** (113 from A, 41 from B, 55 from C).
> Wave status: **Phase 1 complete** (W1–W4). Waiting for the Phase 2 assignment.

## Branches

| Branch | Owner / role | State |
|---|---|---|
| `main` | shared | W0–W2 complete: domain, application layer, all 4 configurations + repositories, ERD draft |
| `Billy-Dev` | Billy · **C** | synced (PR #27) + formatting tidy-up of B3 files; next C4 |
| `Gabriel-Dev` | Gabriel · **A** | synced at `9f21e54` (PR #25); **sync again** before A4/A5 |
| `Neel-Dev` | Neel · **B** | merged as PR #26; **sync** before B4 |

## File tree

```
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
│   └── Services/                             interfaces only: IDeviceAssetService (A), ITelemetryService (B)
└── IoTPlatform.Infrastructure/                → Application, Domain · EF Core 10.0.14
    ├── Persistence/
    │   ├── Configurations/
    │   │   ├── PersistenceConstants.cs           (C) EnumMaxLength = 30 (internal)
    │   │   ├── DeviceAssetConfiguration.cs       (A) unique serial, owned OperatingRange → OperatingMin/Max/Unit, 2 CAST checks, Status index
    │   │   ├── AlertRuleConfiguration.cs         (B) FK Cascade, index (DeviceAssetId, MetricType)
    │   │   ├── TelemetryMetricConfiguration.cs   (B) FK Cascade, indexes (DeviceAssetId, RecordedAtUtc) + (DeviceAssetId, MetricType)
    │   │   └── MaintenanceLogConfiguration.cs    (C) FK Restrict, index (DeviceAssetId, PerformedOnUtc)
    │   ├── IoTPlatformDbContext.cs               (C) implements IUnitOfWork; DbSets DeviceAssets, MaintenanceLogs, AlertRules, TelemetryMetrics
    │   └── DesignTimeDbContextFactory.cs         (C) for dotnet ef; IOTPLATFORM_CONNECTION or LocalDB
    └── Repositories/            DeviceAssetRepository (A), AlertRuleRepository + TelemetryMetricRepository (B), MaintenanceLogRepository (C)
tests/IoTPlatform.UnitTests/                   → all 3 projects · MSTest 4.0.2 · EF Core Sqlite 10.0.14 · coverlet.collector 6.0.4
├── Domain/            SerialNumber, OperatingRange, DeviceAsset, Entity (A) · TelemetryMetric, AlertRule, DeviceAssetAlertRule (B) ·
│                      MaintenanceLog, DeviceAssetMaintenance (C)   (all *Tests)
├── Application/       DeviceAssetMappingsTests (A) · AlertRule/TelemetryMetricMappingsTests (B) · MaintenanceLogMappingsTests (C)
├── Infrastructure/    DeviceAssetRepositoryTests (A) · AlertRule/TelemetryMetricRepositoryTests (B) · MaintenanceLogRepositoryTests, SqliteTestDatabaseTests (C)
├── TestHelpers/       SqliteTestDatabase  (shared repository-test helper)      (C)
└── MSTestSettings.cs  (method-level parallel tests)
```

**Added in W3:** `Persistence/Migrations/` (InitialCreate, C4) · `DependencyInjection.AddInfrastructure` (C4) · `Seeding/JsonSeedLoader` + `Data/*.json` (C5, A5, B4) ·
`blueprint/domain-model.mmd` (A4), `blueprint/system-overview.md` (B4), `blueprint/IoTPlatform-Architecture-Blueprint-Phase1.pdf` (A6, PR #35).

## W3 guide: database and seed data

- **Configurations are frozen** (S2 passed): any change needs Billy, because the `InitialCreate` migration is built from them.
- **Migration (C4, only Billy):** `dotnet ef migrations add InitialCreate --project src/IoTPlatform.Infrastructure --output-dir Persistence/Migrations`,
  then `dotnet ef database update --project src/IoTPlatform.Infrastructure`. After pulling it: everyone runs `database update` once.
- **Seed JSON** (A5, B4, C5): `src/IoTPlatform.Infrastructure/Seeding/Data/`; format and the 8 devices in `shared/Phase-1/SEED_DATA_FORMAT.md`.
  The loader (C5) builds everything through domain constructors/methods, so invalid data stops seeding with an error naming the file and record.
- Deleting a device: alert rules and telemetry go with it (Cascade); **maintenance history blocks the delete** (Restrict) → decommission instead.

## Rules for everyone

- Throw only domain exceptions in Domain. `Guard` is `internal`: usable inside Domain, not from tests or other projects.
- Pass **UTC** times (`DateTime.UtcNow`). `NotInFuture` does not check `DateTimeKind`. Telemetry allows `TelemetryMetric.AllowedClockSkew` (5 min).
- No `Guid? id` constructor parameters: Ids are always generated in the domain.
- Application layer: rules `PHASE_1.md` §4.1, exact signatures §4.2. Children are added **only through `DeviceAsset`**. Saving is `IUnitOfWork`'s job.
- MSTest 4 analyzers: use `Assert.IsEmpty` / `Assert.HasCount`, not `Assert.AreEqual(n, x.Count)` (warning MSTEST0037). PRs need **0 warnings**.
- Repository queries: sort/filter by dates or text, **never by `decimal` columns** (SQLite stores them as text).

## Next up

See **`shared/Phase-1/ROADMAP.md`** §2 for who does what next (phase deadline Fri 2026-11-06).
