# Phase 1 — Core Foundation (Domain, Database, Migrations, Tests, Blueprint)

> Location: `docs/shared/Phase-1/PHASE_1.md` (committed since 2026-12-10; only `docs/local/` is gitignored). Read `CLAUDE.md` (repo root) first for architecture rules and conventions.
> **This file says WHAT to build** (requirements, design, contracts, decisions): the source of truth for Phase 1. If the team changes a design decision, update it here.
> **`ROADMAP.md` (same folder) says WHO builds it, WHEN, and HOW the team works** (task breakdown, schedule, merge order, sync points, progress, handoffs).
> The full list of shared documents and what each is for is in `ROADMAP.md` §0.

---

## 1. Original assignment (from the instructor)

> Your team will scaffold the core foundation of your Industrial IoT Asset & Telemetry Platform. You will implement
> the domain layer, relational database infrastructure, automated migrations, and unit tests validating core business rules.

**1. Solution topography**
- `IoTPlatform.Domain`: pure business entities, value objects, domain exceptions. Zero dependencies.
- `IoTPlatform.Application`: interfaces for repositories, DTOs, and service contracts.
- `IoTPlatform.Infrastructure`: EF Core DbContext, entity configurations, SQL Server repositories, and JSON seed loaders.
- `IoTPlatform.UnitTests`: MSTest suite covering domain rules and repository contracts.

**2. Domain & data scope**
- Entities: `DeviceAsset`, `TelemetryMetric`, `AlertRule`, `MaintenanceLog`.
- Enforce business invariants: serial numbers must follow format masks, operating limits must be positive ranges,
  and status transitions must follow lifecycle rules.
- Relational mapping: configure primary keys, foreign keys, indexes, and constraints using the EF Core Fluent API.

**3. Verification suite**
- Unit tests achieving coverage across all domain invariant methods.

**4. Architecture Blueprint Document (single PDF)**
- System Overview: problem statement and high-level platform scope.
- Domain Model Diagram: class diagram showing entities, value objects, and relationships.
- Entity Relationship Diagram (ERD): relational schema detailing keys, constraints, and data types.
- Team Contributions Table: specific responsibilities and git commits attributed to each team member.

**Submission checklist**
- [ ] Multi-project solution compiles cleanly via `dotnet build`.
- [ ] All unit tests pass via `dotnet test`.
- [ ] EF Core migrations generate tables matching the ERD.
- [ ] Architecture Blueprint PDF contains all required diagrams and team contribution logs.
- [ ] Submitted via LMS by all group members with the GitHub repository URL.

---

## 2. Scenario (for the System Overview)

*Proposed; the team may change it.* A mid-sized industrial site (e.g. a water treatment plant or a mining/processing facility)
runs hundreds of connected devices. Today, device inventory lives in spreadsheets, sensor readings are not centrally
stored, threshold alerts are configured inconsistently, and maintenance history is on paper. The platform provides one
system of record for **assets**, their **telemetry**, the **alert rules** that watch it, and their **maintenance history**.
Phase 1 builds the validated domain model and the database. Later phases add APIs, ingestion, alert evaluation, and dashboards.

---

## 3. Domain specification (agreed)

### 3.1 Enums

| Enum | Values |
|---|---|
| `DeviceStatus` | `Provisioned`, `Active`, `UnderMaintenance`, `Decommissioned` |
| `DeviceType` | `Sensor`, `Pump`, `Motor`, `Compressor`, `Gateway` |
| `MetricType` | `Temperature`, `Pressure`, `Vibration`, `FlowRate`, `Humidity`, `Voltage` |
| `AlertSeverity` | `Info`, `Warning`, `Critical` |
| `ComparisonOperator` | `GreaterThan`, `LessThan` |
| `MaintenanceType` | `Inspection`, `Repair`, `PartReplacement`, `Calibration` |

Enums are stored in the database **as strings** (`HasConversion<string>()`, max length 30) so the ERD and the data are readable.

### 3.2 Value objects

**`SerialNumber`** (`sealed record`)
- Format mask: `IOT-####-AA`, meaning the literal `IOT-`, 4 digits, `-`, and 2 uppercase letters. Example: `IOT-0042-PX`.
- Regex: `^IOT-\d{4}-[A-Z]{2}$`. Store it as `public const string Pattern`, with `MaxLength = 11`.
- Creation: trim whitespace, convert to upper-case (invariant culture), then validate.
- Throws `InvalidSerialNumberException` if the input is null, empty, whitespace, or does not match.
- Exposes `Value` and overrides `ToString()` to return `Value`.

**`OperatingRange`** (`sealed record`, properties `Min`, `Max` as `decimal`, plus `Unit` as `string`)
- Invariant ("operating limits must be positive ranges"): `Min >= 0`, `Max > Min`. `Unit` is required, max 20 chars.
- Throws `InvalidOperatingRangeException`.
- Method: `bool Contains(decimal value)`, inclusive on both ends.

### 3.3 Entities

All entities inherit from `Entity` (in `Domain/Common`), which has `Guid Id` and equality by Id.

**`DeviceAsset`** (aggregate root)
| Property | Type | Rules |
|---|---|---|
| `Id` | `Guid` | PK |
| `SerialNumber` | `SerialNumber` | required, **unique** |
| `Name` | `string` | required, 1–100 chars |
| `DeviceType` | `DeviceType` | required |
| `Location` | `string` | required, 1–150 chars |
| `Status` | `DeviceStatus` | starts as `Provisioned` |
| `OperatingRange` | `OperatingRange` | required |
| `InstalledOnUtc` | `DateTime` | required, not in the future |
| `CreatedAtUtc` | `DateTime` | set on creation |
| `AlertRules` | `IReadOnlyCollection<AlertRule>` | via `AddAlertRule(...)` |
| `MaintenanceLogs` | `IReadOnlyCollection<MaintenanceLog>` | via `LogMaintenance(...)` |

Behaviour:
- `ChangeStatus(DeviceStatus newStatus)` enforces the lifecycle (§3.4).
- Convenience methods: `Activate()`, `StartMaintenance()`, `CompleteMaintenance()`, `Decommission()`.
- `Rename(string)`, `Relocate(string)`, and `UpdateOperatingRange(OperatingRange)` are not allowed when `Decommissioned`.
- `AddAlertRule(...)` and `LogMaintenance(...)` throw `DeviceDecommissionedException` when the device is `Decommissioned`.

**`TelemetryMetric`** (separate aggregate; high volume, references the device by Id only)
| Property | Type | Rules |
|---|---|---|
| `Id` | `Guid` | PK |
| `DeviceAssetId` | `Guid` | FK → DeviceAsset, required (not `Guid.Empty`) |
| `MetricType` | `MetricType` | required |
| `Value` | `decimal` | precision (18,4) |
| `Unit` | `string` | required, 1–20 chars |
| `RecordedAtUtc` | `DateTime` | required; not more than 5 minutes in the future (clock skew) |

**`AlertRule`** (child of DeviceAsset)
| Property | Type | Rules |
|---|---|---|
| `Id` | `Guid` | PK |
| `DeviceAssetId` | `Guid` | FK → DeviceAsset |
| `Name` | `string` | required, 1–100 chars |
| `MetricType` | `MetricType` | required |
| `Operator` | `ComparisonOperator` | required |
| `Threshold` | `decimal` | (18,4) |
| `Severity` | `AlertSeverity` | required |
| `IsEnabled` | `bool` | default `true`; `Enable()` / `Disable()` |

Behaviour: `bool IsTriggeredBy(TelemetryMetric metric)` returns true only if the rule is enabled, the metric belongs to the
same device and has the same `MetricType`, and the value breaches the threshold according to `Operator`.

**`MaintenanceLog`** (child of DeviceAsset)
| Property | Type | Rules |
|---|---|---|
| `Id` | `Guid` | PK |
| `DeviceAssetId` | `Guid` | FK → DeviceAsset |
| `MaintenanceType` | `MaintenanceType` | required |
| `Technician` | `string` | required, 1–100 chars |
| `Description` | `string` | required, 1–1000 chars |
| `PerformedOnUtc` | `DateTime` | required, not in the future |

### 3.4 Device status lifecycle

```
                 ┌──────────────────────────────┐
Provisioned ──► Active ◄──► UnderMaintenance    │
     │            │               │             ▼
     └────────────┴───────────────┴────►  Decommissioned (terminal)
```

| From \ To | Provisioned | Active | UnderMaintenance | Decommissioned |
|---|---|---|---|---|
| Provisioned | ✗ | ✓ | ✗ | ✓ |
| Active | ✗ | ✗ | ✓ | ✓ |
| UnderMaintenance | ✗ | ✓ | ✗ | ✓ |
| Decommissioned | ✗ | ✗ | ✗ | ✗ |

- Transitioning to the same status is **invalid**.
- An invalid transition throws `InvalidStatusTransitionException(from, to)`.
- Implement this as a static `IReadOnlyDictionary<DeviceStatus, DeviceStatus[]> AllowedTransitions`, plus a static
  `bool CanTransition(DeviceStatus from, DeviceStatus to)` helper that tests can call.

### 3.5 Domain exceptions (`Domain/Exceptions`)
- `DomainException` (abstract base, inherits `Exception`)
- `InvalidSerialNumberException`
- `InvalidOperatingRangeException`
- `InvalidStatusTransitionException`
- `DeviceDecommissionedException`
- `DomainValidationException` (generic: empty name, too long, future date, empty Guid, ...)

### 3.6 Agreed constructor and method signatures (team contract)

Code against these exactly. Change one only after telling the team, and update it here.

```csharp
// DeviceAsset (A)
public DeviceAsset(SerialNumber serialNumber, string name, DeviceType deviceType,
                   string location, OperatingRange operatingRange, DateTime installedOnUtc)
public const int NameMaxLength = 100, LocationMaxLength = 150;
public IReadOnlyCollection<AlertRule> AlertRules { get; }            // backed by private List<AlertRule> _alertRules
public IReadOnlyCollection<MaintenanceLog> MaintenanceLogs { get; }  // backed by private List<MaintenanceLog> _maintenanceLogs
private void EnsureNotDecommissioned()                               // throws DeviceDecommissionedException

// In DeviceAsset, written by B (marked spot)
public AlertRule AddAlertRule(string name, MetricType metricType, ComparisonOperator @operator,
                              decimal threshold, AlertSeverity severity)
// In DeviceAsset, written by C (marked spot)
public MaintenanceLog LogMaintenance(MaintenanceType maintenanceType, string technician,
                                     string description, DateTime performedOnUtc)

// TelemetryMetric (B)
public TelemetryMetric(Guid deviceAssetId, MetricType metricType, decimal value, string unit, DateTime recordedAtUtc)
public const int UnitMaxLength = 20;
public static readonly TimeSpan AllowedClockSkew = TimeSpan.FromMinutes(5);

// AlertRule (B)
public AlertRule(Guid deviceAssetId, string name, MetricType metricType, ComparisonOperator @operator,
                 decimal threshold, AlertSeverity severity)
public const int NameMaxLength = 100;

// MaintenanceLog (C)
public MaintenanceLog(Guid deviceAssetId, MaintenanceType maintenanceType, string technician,
                      string description, DateTime performedOnUtc)
public const int TechnicianMaxLength = 100, DescriptionMaxLength = 1000;
```

- Every entity inherits `Entity`, has a `private` parameterless ctor for EF, calls `base(Guid.NewGuid())`, validates with `Guard`
  (throwing only domain exceptions), and takes **UTC** times.
- `AddAlertRule` / `LogMaintenance`: call `EnsureNotDecommissioned()`, create the child with this device's `Id`, add it to the list, and return it.

---

## 4. Application layer

**Repository interfaces** (`Application/Abstractions/Repositories`):
- `IDeviceAssetRepository`: `GetByIdAsync`, `GetBySerialNumberAsync`, `ListAsync`, `ListByStatusAsync`,
  `ExistsBySerialNumberAsync`, `AddAsync`, `Update`, `Remove`
- `ITelemetryMetricRepository`: `AddAsync`, `AddRangeAsync`, `GetForDeviceAsync(deviceId, fromUtc, toUtc)`, `GetLatestAsync(deviceId, metricType)`
- `IAlertRuleRepository`: `GetByIdAsync`, `GetForDeviceAsync`, `GetEnabledForMetricAsync(deviceId, metricType)`
- `IMaintenanceLogRepository`: `GetForDeviceAsync`, `GetByIdAsync`
- `IUnitOfWork`: `Task<int> SaveChangesAsync(CancellationToken)`

**DTOs** (`Application/DTOs`): `DeviceAssetDto`, `TelemetryMetricDto`, `AlertRuleDto`, `MaintenanceLogDto` (records with plain types),
plus simple mapping extension methods (`ToDto()`).

**Service contracts** (`Application/Services`, interfaces only in Phase 1): `IDeviceAssetService`, `ITelemetryService`.

### 4.1 Application conventions (team contract, set 2026-11-04 by Billy as roadmap owner)

- Single lookups return `Task<T?>`; lists return `Task<IReadOnlyList<T>>`. Every async method ends in `Async` and takes `CancellationToken cancellationToken = default`.
  `Update` / `Remove` are synchronous (they only mark the entity in EF Core's change tracker; `SaveChangesAsync` writes).
- **Saving:** change the entity or aggregate, then call `IUnitOfWork.SaveChangesAsync()`. Repositories only have `Add*` methods for
  aggregate roots and high-volume data (`DeviceAsset`, `TelemetryMetric`). `AlertRule` and `MaintenanceLog` are added **only through
  `DeviceAsset.AddAlertRule` / `LogMaintenance`**, so the "not decommissioned" rule always runs.
- DTOs: `sealed record`s in `Application/DTOs` with plain types (Guid, string, decimal, bool, DateTime; enums as `string`).
  Mapping: one static class per entity, `<Entity>Mappings` with `public static <Entity>Dto ToDto(this <Entity> entity)`.
- No service implementations, use-case classes or `Features/` folder in Phase 1.

### 4.2 Exact signatures (team contract, code against these)

`CancellationToken cancellationToken = default` is the last parameter of every async method; written as `ct` below for space.
One public type per file. Service methods marked *(owner may extend)* are a minimum: tell the team before changing one.

```csharp
// ── Repositories: Application/Abstractions/Repositories ──
public interface IDeviceAssetRepository                                   // A3
{
    Task<DeviceAsset?> GetByIdAsync(Guid id, ct);                         // loads AlertRules + MaintenanceLogs
    Task<DeviceAsset?> GetBySerialNumberAsync(SerialNumber serialNumber, ct);
    Task<IReadOnlyList<DeviceAsset>> ListAsync(ct);
    Task<IReadOnlyList<DeviceAsset>> ListByStatusAsync(DeviceStatus status, ct);
    Task<bool> ExistsBySerialNumberAsync(SerialNumber serialNumber, ct);
    Task AddAsync(DeviceAsset device, ct);
    void Update(DeviceAsset device);
    void Remove(DeviceAsset device);
}
public interface ITelemetryMetricRepository                               // B2
{
    Task AddAsync(TelemetryMetric metric, ct);
    Task AddRangeAsync(IEnumerable<TelemetryMetric> metrics, ct);
    Task<IReadOnlyList<TelemetryMetric>> GetForDeviceAsync(Guid deviceAssetId, DateTime fromUtc, DateTime toUtc, ct);
    Task<TelemetryMetric?> GetLatestAsync(Guid deviceAssetId, MetricType metricType, ct);
}
public interface IAlertRuleRepository                                     // B2 (no AddAsync: rules are added via DeviceAsset)
{
    Task<AlertRule?> GetByIdAsync(Guid id, ct);
    Task<IReadOnlyList<AlertRule>> GetForDeviceAsync(Guid deviceAssetId, ct);
    Task<IReadOnlyList<AlertRule>> GetEnabledForMetricAsync(Guid deviceAssetId, MetricType metricType, ct);
}
public interface IMaintenanceLogRepository                                // C3 (no AddAsync: logs are added via DeviceAsset)
{
    Task<MaintenanceLog?> GetByIdAsync(Guid id, ct);
    Task<IReadOnlyList<MaintenanceLog>> GetForDeviceAsync(Guid deviceAssetId, ct);   // newest first (PerformedOnUtc)
}

// ── DTOs: Application/DTOs (enums as string) + <Entity>Mappings.ToDto() ──
public sealed record DeviceAssetDto(Guid Id, string SerialNumber, string Name, string DeviceType, string Location, string Status,
    decimal OperatingMin, decimal OperatingMax, string OperatingUnit, DateTime InstalledOnUtc, DateTime CreatedAtUtc);   // A3
public sealed record TelemetryMetricDto(Guid Id, Guid DeviceAssetId, string MetricType, decimal Value, string Unit,
    DateTime RecordedAtUtc);                                                                                           // B2
public sealed record AlertRuleDto(Guid Id, Guid DeviceAssetId, string Name, string MetricType, string Operator,
    decimal Threshold, string Severity, bool IsEnabled);                                                               // B2
public sealed record MaintenanceLogDto(Guid Id, Guid DeviceAssetId, string MaintenanceType, string Technician,
    string Description, DateTime PerformedOnUtc);                                                                      // C3

// ── Services: Application/Services (interfaces only) ──
public interface IDeviceAssetService                                      // A3 (owner may extend)
{
    Task<DeviceAssetDto> RegisterAsync(string serialNumber, string name, DeviceType deviceType, string location,
        decimal operatingMin, decimal operatingMax, string operatingUnit, DateTime installedOnUtc, ct);
    Task<DeviceAssetDto?> GetByIdAsync(Guid id, ct);
    Task<DeviceAssetDto> ChangeStatusAsync(Guid id, DeviceStatus newStatus, ct);
}
public interface ITelemetryService                                        // B2 (owner may extend)
{
    Task<TelemetryMetricDto> RecordAsync(Guid deviceAssetId, MetricType metricType, decimal value, string unit,
        DateTime recordedAtUtc, ct);
    Task<IReadOnlyList<TelemetryMetricDto>> GetForDeviceAsync(Guid deviceAssetId, DateTime fromUtc, DateTime toUtc, ct);
}
```
- Tests for the application layer: one `ToDto_ValidEntity_CopiesAllFields` test per mapping class. Interfaces have no behaviour to test.
- Ordering in repositories: sort by **dates**, never by `decimal` columns (SQLite can't, §5.2).

---

## 5. Infrastructure layer

**NuGet packages:** `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`,
`Microsoft.Extensions.DependencyInjection.Abstractions` (all on the same major version as the .NET SDK).

**`IoTPlatformDbContext`** has 4 `DbSet`s and implements `IUnitOfWork`. `OnModelCreating` calls
`modelBuilder.ApplyConfigurationsFromAssembly(...)`.

**Fluent API: required mappings** (one `IEntityTypeConfiguration<T>` per entity):

| Table | Must configure |
|---|---|
| `DeviceAssets` | PK `Id`; `SerialNumber` converted to string, `nvarchar(11)`, **unique index** `IX_DeviceAssets_SerialNumber`; `Name` nvarchar(100) required; `Location` nvarchar(150); `Status`/`DeviceType` as strings nvarchar(30); index on `Status`; `OperatingRange` as owned type → columns `OperatingMin`, `OperatingMax` (decimal(18,4)), `OperatingUnit` nvarchar(20); **check constraints** `CK_DeviceAssets_OperatingRange_Positive` (`CAST(OperatingMin AS REAL) >= 0`) and `CK_DeviceAssets_OperatingRange_Order` (`CAST(OperatingMax AS REAL) > CAST(OperatingMin AS REAL)`; the `CAST` is needed because SQLite stores decimals as TEXT); backing fields for the collections |
| `TelemetryMetrics` | PK; FK `DeviceAssetId` → DeviceAssets (**cascade**); `Value` decimal(18,4); `Unit` nvarchar(20); **composite index** `(DeviceAssetId, RecordedAtUtc)`; index `(DeviceAssetId, MetricType)` |
| `AlertRules` | PK; FK → DeviceAssets (**cascade**); `Threshold` decimal(18,4); `Name` nvarchar(100); index `(DeviceAssetId, MetricType)` |
| `MaintenanceLogs` | PK; FK → DeviceAssets (**restrict**, history must not be silently deleted); `Description` nvarchar(1000); `Technician` nvarchar(100); index `(DeviceAssetId, PerformedOnUtc)` |

Use `datetime2` for all `DateTime` columns. Reuse the `MaxLength` constants from the domain types.

**`DesignTimeDbContextFactory`** reads the env var `IOTPLATFORM_CONNECTION`, falling back to the LocalDB string in `CLAUDE.md`,
and wires `UseSeeding` / `UseAsyncSeeding` to the `JsonSeedLoader` (see §5.1).

**Repositories:** EF Core implementations in `Infrastructure/Repositories`. `DeviceAssetRepository.GetByIdAsync` eagerly loads
`AlertRules` and `MaintenanceLogs`.

**`DependencyInjection.AddInfrastructure(services, connectionString)`** registers the DbContext, the repositories, `IUnitOfWork`, and the seed loader.

**JSON seed loader** (`Infrastructure/Seeding`):
- Files: `Seeding/Data/devices.json`, `telemetry.json`, `alert-rules.json`, `maintenance-logs.json`
  (set `CopyToOutputDirectory = PreserveNewest` in the `.csproj`).
- About 8 devices (a mix of types and statuses), about 50 telemetry readings, about 10 alert rules, and about 8 maintenance logs. All data must be valid.
- `JsonSeedLoader.SeedAsync()` deserializes into seed DTOs, then **builds entities through domain constructors and methods**
  (so invariants run). It is **idempotent**: it does nothing if `DeviceAssets` already has rows.
- Links between files use the device `serialNumber` (not Guids), so the JSON stays readable. Exact format and the 8 devices: `SEED_DATA_FORMAT.md`.

### 5.1 Team database workflow

- **No shared database server.** Each member runs their own local SQL Server (LocalDB by default) with their own `IoTPlatformDb`.
  The database is shared **as code**: Fluent configurations + migration files + JSON seed files, all committed to git.
  Anyone can rebuild an identical database from a fresh clone.
- **One migration owner (Member C) in Phase 1.** Other members do NOT run `dotnet ef migrations add`. They change Fluent
  configurations in their PR, and C generates the migration after merging. This avoids conflicting `IoTPlatformDbContextModelSnapshot.cs` files.
- **Never edit or delete a migration that has been merged to `main`.** To change the schema, add a new migration.
  Before merging, an unpushed migration can be undone with `dotnet ef migrations remove`.
- **Seeding runs on `database update`:** `DesignTimeDbContextFactory` configures EF Core's `UseSeeding` / `UseAsyncSeeding`
  to call the `JsonSeedLoader`, so one command creates the tables and loads the sample data. Seed JSON files are located in
  `Seeding/Data` **next to `IoTPlatform.Infrastructure.dll`** (copied there by `CopyToOutputDirectory`). Changed 2026-11-05 (C5) from
  `AppContext.BaseDirectory`, which under `dotnet ef` points at the EF tool's own folder.
- **After pulling `main`:** run `dotnet ef database update --project src/IoTPlatform.Infrastructure`.
- **If a local database gets messed up:** `dotnet ef database drop --force --project src/IoTPlatform.Infrastructure`, then `database update`.
- **Connection strings:** LocalDB users need nothing. A member using a named instance (e.g. `localhost\SQLEXPRESS`) sets the
  `IOTPLATFORM_CONNECTION` environment variable on their own machine. Connection strings are never committed with passwords.
- **Unit tests never touch SQL Server.** They use SQLite in-memory, so `dotnet test` works on every machine with no setup.

### 5.2 Shared EF configuration rules (team contract)

So that the four configurations, written by three people, fit together:

- Every entity: `builder.Property(x => x.Id).ValueGeneratedNever();` (Ids come from the domain).
- Enums: `.HasConversion<string>().HasMaxLength(PersistenceConstants.EnumMaxLength)` (`= 30`, in `Persistence/Configurations/PersistenceConstants.cs`).
  `DateTime`: `.HasColumnType("datetime2")`. Decimals: `.HasPrecision(18, 4)`. Max lengths: reuse the domain `const`s (§3.6).
- **The child's configuration owns the relationship** (`DeviceAssetConfiguration` does **not** configure it):
  - `AlertRuleConfiguration`: `HasOne<DeviceAsset>().WithMany(d => d.AlertRules).HasForeignKey(r => r.DeviceAssetId).OnDelete(DeleteBehavior.Cascade)`
  - `TelemetryMetricConfiguration`: `HasOne<DeviceAsset>().WithMany().HasForeignKey(m => m.DeviceAssetId).OnDelete(DeleteBehavior.Cascade)`
  - `MaintenanceLogConfiguration`: `HasOne<DeviceAsset>().WithMany(d => d.MaintenanceLogs).HasForeignKey(l => l.DeviceAssetId).OnDelete(DeleteBehavior.Restrict)`
- `DeviceAssetConfiguration`: `Navigation(d => d.AlertRules).UsePropertyAccessMode(PropertyAccessMode.Field)` (same for `MaintenanceLogs`),
  plus serial conversion, unique index, owned `OperatingRange`, check constraints and the `Status` index (table above).
- Each member adds their own `DbSet` line(s) to `IoTPlatformDbContext`. Configurations are picked up automatically.
- Tests run on SQLite: no SQL Server-only SQL (e.g. `HasDefaultValueSql("SYSUTCDATETIME()")`), and no `ORDER BY` or comparisons on `decimal` columns in queries.
- **Only C runs `dotnet ef migrations add`.**

---

## 6. Unit tests (`tests/IoTPlatform.UnitTests`)

Goal: **every domain invariant method is covered**, on both the valid and invalid paths.

**Domain tests (minimum list)**
- `SerialNumberTests`: valid examples; lowercase input normalized; whitespace trimmed; `[DataRow]` invalid cases
  (`null`, `""`, `"   "`, `"IOT-123-AB"`, `"IOT-12345-AB"`, `"IOT-0001-A1"`, `"ABC-0001-AB"`, `"IOT0001AB"`); value equality.
- `OperatingRangeTests`: valid range; `Min < 0`; `Max == Min`; `Max < Min`; empty unit; `Contains` at the boundaries and outside.
- `DeviceAssetTests`: valid creation starts as `Provisioned`; invalid name/location/future install date;
  **every allowed transition succeeds** and **every forbidden transition throws** (use `[DataRow]` over the full table in §3.4);
  same-status transition throws; `AddAlertRule` / `LogMaintenance` / `Rename` throw when decommissioned.
- `TelemetryMetricTests`: empty device Id; empty unit; future timestamp beyond skew; valid creation.
- `AlertRuleTests`: invalid name; `IsTriggeredBy` for GreaterThan/LessThan, equal-to-threshold (not triggered),
  different metric type, different device, and disabled rule.
- `MaintenanceLogTests`: required fields, length limits, future date.
- `EntityTests` (added at S1): same Id and type → equal; different Id → not equal; different type with the same Id → not equal; `==` / `!=`; `GetHashCode` matches for equal entities.

**Repository contract tests** (SQLite in-memory; package `Microsoft.EntityFrameworkCore.Sqlite`)
- Use a shared helper that opens a `SqliteConnection("DataSource=:memory:")`, builds the context, and calls `EnsureCreated()`.
- Tests: add then get by Id round-trip (including the owned `OperatingRange` and child collections); `GetBySerialNumberAsync`;
  duplicate serial number violates the unique index; `ListByStatusAsync`; telemetry time-window query; `GetEnabledForMetricAsync`;
  seed loader is idempotent (running it twice leaves the same row counts).

**Commands:** `dotnet test`; coverage with `dotnet test --collect:"XPlat Code Coverage"`.

---

## 7. Architecture Blueprint PDF (`blueprint/` at repo root, committed; NOT inside `docs/`)

Sections:
1. **System Overview**: problem statement (§2), stakeholders, platform scope, and what Phase 1 delivers versus later phases.
2. **Domain Model Diagram**: UML class diagram (Mermaid `classDiagram` source in `blueprint/domain-model.mmd`)
   with entities, value objects, enums, multiplicities (DeviceAsset 1 — * TelemetryMetric / AlertRule / MaintenanceLog), and key methods.
3. **ERD**: Mermaid `erDiagram` source in `blueprint/erd.mmd`, showing all tables, columns, SQL types, PK/FK/UK markers,
   indexes, and check constraints. **It must match the generated migration**, so cross-check it against the `InitialCreate` migration file.
4. **Team Contributions Table**: Member | Responsibilities | Key commits (short hash + message).
   Get commits with `git log --oneline --author="<name>"`.

Export to a single PDF: `blueprint/IoTPlatform-Architecture-Blueprint-Phase1.pdf`.

---

## 8. Open questions (ask the team or instructor; do not guess)
- The team uses .NET 10 and SQL Server. Confirm the instructor has no other version requirement.
- Is the `IOT-####-AA` serial mask acceptable, or should the team design a richer mask?
- Does "positive ranges" mean `Min >= 0` (current interpretation) or just `Max > Min`?
- Is a coverage percentage target expected? (Plan: 100% of domain invariant methods.)

---

## 9. Team & ownership

| Role | Member | GitHub | Branch | Owns (through every layer: Domain → Application → Infrastructure → Tests) |
|---|---|---|---|---|
| **A** Device Asset & domain foundation | Gabriel | `Gab07Con23` (commits as `Gabriel-C`) | `Gabriel-Dev` | `Entity`, `Guard`, enums, exceptions, value objects, `DeviceAsset`; Domain Model Diagram |
| **B** Telemetry & Alerts | Neel | `neel7473` (commits as `Neel Sanjaybhai Patel`) | `Neel-Dev` | `TelemetryMetric`, `AlertRule`, `AddAlertRule`; System Overview |
| **C** Maintenance & persistence plumbing | Billy | `GoDZz412` | `Billy-Dev` | `MaintenanceLog`, `LogMaintenance`, `IUnitOfWork`, DbContext, factory, DI, seed loader, SQLite test helper, all migrations; ERD |

The task breakdown per member, the schedule, the merge order and the progress tracker are in **`ROADMAP.md`** (same folder).
When using Claude Code, tell it your role (e.g. "I am Member B"). It should only work inside that role's scope.

---

## 10. Decisions log

| Decision | Status |
|---|---|
| Product, entities and invariants: given by the instructor | Fixed |
| .NET 10, EF Core 10, SQL Server (not MySQL), MSTest, SQLite in-memory for repository tests | Decided |
| `CLAUDE.md` (root) and `docs/` are local-only and gitignored; deliverables live in `blueprint/` | Decided |
| Team of 3, vertical-slice roles: A = Gabriel, B = Neel, C = Billy (§9) | Decided |
| Database: local SQL Server per member, shared as code (migrations + seed JSON); no shared/cloud server (§5.1) | Decided |
| Only Member C creates migrations in Phase 1 (§5.1) | Decided |
| One long-lived branch per member (`Billy-Dev`, `Gabriel-Dev`, `Neel-Dev`), PR per slice into `main`, sync `main` back after each merge | Decided |
| Constructor/method signatures (§3.6) and EF configuration rules, with child configs owning the FK (§5.2) | Decided 2026-11-03 (set by Billy as roadmap owner) |
| Phase 1 deadline **Fri 2026-11-06**; work in 4 waves with sync points (`ROADMAP.md`) | Decided 2026-11-03 |
| Rebalanced for the deadline: **A assembles the PDF** (was B) and **A writes `devices.json`** (was C) | Decided 2026-11-03 |
| Phase docs live in `docs/shared/Phase-<n>/`; handoff per PR (template ROADMAP §5), **collected per wave in `WAVE_<n>.md`** (changed 2026-11-04 to send fewer files) | Decided 2026-11-03, updated 2026-11-04 |
| No per-task deadlines (each member sets their own timeline; order + phase deadline still apply); fixed review rotation removed (each member self-reviews, **Billy approves every PR** before it merges into `main`); a handoff file is required for every merged task (`ROADMAP.md` §4) | Decided 2026-11-04 (team) |
| Application conventions and exact signatures for repositories, DTOs and services (§4.1, §4.2) | Decided 2026-11-04 (Billy, roadmap owner) |
| Seed data: water-treatment-plant scenario, 8 fixed devices, JSON format and loader behaviour (`SEED_DATA_FORMAT.md`) | Decided 2026-11-04 (Billy, approved) |
| The shared documents are the team's source of information: read them instead of waiting for chat messages (`ROADMAP.md` §0) | Decided 2026-11-04 |
| Check constraints use `CAST(... AS REAL)` (SQLite stores decimal as TEXT, plain comparison would compare text) | Decided 2026-11-05 (Billy) |
| Teammates receive **one brief each** (`BRIEF_<role>_<name>.md`, readable + uploadable to their chatbot) instead of the full doc pack; the full docs stay with Billy as the source of truth | Decided 2026-11-05 (Billy) |
| S1 review: `Entity` equality gets tests (`EntityTests`, in A3); `coverlet.collector` added to the test project (in C3); `AddAlertRule` lives in B3 | Decided 2026-11-04 (Billy, at S1) |
| Serial mask, "positive range" meaning, coverage target (§8) | Open: confirm with the instructor |
