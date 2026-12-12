# Phase 1, Waves 0–1: what was built and how to use it

> **One file for all W0/W1 handoffs** (replaces the separate `handoffs/*.md` files). Written by Billy (C) at **S1, Wed 2026-11-04 23:45**.
> `main` = `7c2ecfe` · `dotnet build` 0 warnings · `dotnet test` **152/152** (A 96 · B 33 · C 23).
> Next steps per person: `ROADMAP.md` §2.1. Code map + W2 guide: `PROJECT_STRUCTURE.md`. Exact signatures: `PHASE_1.md` §3.6 / §4.2.

## Contents
1. Summary and S1 review
2. P1-W0-A1: Domain foundation (Gabriel)
3. P1-W0-C1: Persistence plumbing (Billy)
4. P1-W1-B1: TelemetryMetric + AlertRule (Neel)
5. P1-W1-C2: MaintenanceLog (Billy)
6. P1-W1-A2: DeviceAsset aggregate (Gabriel)
7. P1-W2-B2: Alert/Telemetry application layer (Neel, merged early)
8. Process notes

---

## 1. Summary and S1 review

| Task | Owner | What's on `main` | PR | Tests |
|---|---|---|---|---|
| W0-A1 | Gabriel | `Entity`, `Guard`, 6 enums, 6 exceptions, `SerialNumber`, `OperatingRange` | #6 | 35 |
| W0-C1 | Billy | `IUnitOfWork`, `IoTPlatformDbContext`, `DesignTimeDbContextFactory`, `SqliteTestDatabase` | #1 | 5 |
| W1-B1 | Neel | `TelemetryMetric`, `AlertRule` (`IsTriggeredBy`) | #9, #12 | 31 |
| W1-C2 | Billy | `MaintenanceLog`, `PersistenceConstants` | #11 | 18 |
| W1-A2 | Gabriel | `DeviceAsset` aggregate + full lifecycle | #18 | 61 |
| W2-B2 | Neel | Alert/telemetry repository interfaces, DTOs + mappings, `ITelemetryService` | #17 | 2 |

**Instructor requirements covered:** serial format mask ✅ · positive operating ranges ✅ · lifecycle transitions (all 16 cells tested) ✅ ·
no entity can be built invalid (every constructor validates through `Guard`) ✅ · Domain has zero dependencies ✅.

**Coverage at S1:** Domain **89%** of lines (`Guard`, `SerialNumber`, `OperatingRange` 100%, `DeviceAsset` 98%, `AlertRule` 90%,
`TelemetryMetric` 84%, `MaintenanceLog` 78%, **`Entity` 38%**), Application 100%. The misses in the entities are their private EF Core
constructors (W2 repository tests cover them) and one unreachable `switch` default.

**Actions (already in the W2 tasks):** A3 adds `EntityTests` (equality by Id has no tests) · C3 adds `coverlet.collector` to the test project
(`dotnet test --collect:"XPlat Code Coverage"` currently produces nothing) · later phase: `AllowedTransitions` exposes mutable arrays.

---

## 2. P1-W0-A1: Domain foundation (Gabriel · PR #6)

**What's done** (`src/IoTPlatform.Domain/`)

| Area | Files |
|---|---|
| Base class | `Common/Entity.cs`: `Guid Id` (protected set), equality by Id **and** type, ctor rejects `Guid.Empty` |
| Helpers | `Common/Guard.cs` (internal): shared validation, throws `DomainValidationException` |
| Enums | `DeviceStatus`, `DeviceType`, `MetricType`, `AlertSeverity`, `ComparisonOperator`, `MaintenanceType` |
| Exceptions | `DomainException` (abstract base), `DomainValidationException(message)`, `InvalidSerialNumberException(attemptedValue)`, `InvalidOperatingRangeException(message)`, `InvalidStatusTransitionException(from, to)`, `DeviceDecommissionedException(deviceId)` |
| Value objects | `SerialNumber` (`IOT-####-AA`, `Create` / `TryCreate`, trims + upper-cases, `MaxLength = 11`), `OperatingRange` (`Min >= 0`, `Max > Min`, unit ≤ 20, `Contains` inclusive) |

**How to use it**

| `Guard` method | Use for |
|---|---|
| `RequiredText(value, field, maxLength)` | Required, trimmed string, 1..max chars (returns the trimmed value) |
| `NotEmpty(guid, field)` | Foreign-key Guids that must not be `Guid.Empty` |
| `NotInFuture(dateUtc, field, tolerance?)` | Dates; telemetry passes `TelemetryMetric.AllowedClockSkew` |
| `Defined(enumValue, field)` | Reject undefined enum values (e.g. `(MetricType)999`) |
| `Required(obj, field)` | Required references (null check) |

```csharp
var serial = SerialNumber.Create("iot-0042-px");     // trims, upper-cases, validates → "IOT-0042-PX"
var range  = new OperatingRange(0m, 100m, "°C");
range.Contains(50m);                                 // inclusive on both ends
```

**Watch out**
- Throw **only domain exceptions** for business rules (never `ArgumentException`).
- Don't edit A's files in `Common/`, `Enums/`, `Exceptions/`, `ValueObjects/`; ask Gabriel.
- EF: `builder.Property(x => x.Id).ValueGeneratedNever();` on every entity, or adding a child with a preset Guid to a loaded device fails at `SaveChanges`.
- Open question for the instructor: "positive range" read as `Min >= 0` (one-line change if not).

---

## 3. P1-W0-C1: Persistence plumbing (Billy · PR #1 · commits `25ce244`, `c31e0d1`)

**What's done**

| File | Purpose |
|---|---|
| `Application/Abstractions/Repositories/IUnitOfWork.cs` | `Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)` |
| `Infrastructure/Persistence/IoTPlatformDbContext.cs` | The DbContext; implements `IUnitOfWork`; auto-applies every `IEntityTypeConfiguration<T>` in Infrastructure. **No `DbSet`s yet** |
| `Infrastructure/Persistence/DesignTimeDbContextFactory.cs` | Used by `dotnet ef`; reads `IOTPLATFORM_CONNECTION`, falls back to LocalDB |
| `tests/.../TestHelpers/SqliteTestDatabase.cs` | Shared SQLite in-memory database for repository tests |

Packages (all **10.0.14**): EF Core SqlServer + Design (Infrastructure), EF Core Sqlite (UnitTests).
`System.Security.Cryptography.Pkcs` 10.0.14 overrides a vulnerable version pulled in by SqlClient. **Don't remove it.**

**How to use it**
```csharp
// 1. Your DbSet line(s) in IoTPlatformDbContext (each member adds their own):
public DbSet<DeviceAsset> DeviceAssets => Set<DeviceAsset>();              // A3
public DbSet<TelemetryMetric> TelemetryMetrics => Set<TelemetryMetric>();  // B3
public DbSet<AlertRule> AlertRules => Set<AlertRule>();                    // B3
public DbSet<MaintenanceLog> MaintenanceLogs => Set<MaintenanceLog>();     // C3

// 2. Your mapping: Infrastructure/Persistence/Configurations/<Entity>Configuration.cs (picked up automatically)

// 3. Repository tests:
using var db = SqliteTestDatabase.Create();               // fresh DB, all tables created
var repo = new DeviceAssetRepository(db.Context);
await repo.AddAsync(device);
await db.Context.SaveChangesAsync();
using var readContext = db.CreateNewContext();            // second context: real DB read, not EF's cache
var loaded = await new DeviceAssetRepository(readContext).GetByIdAsync(device.Id);
```
One `SqliteTestDatabase` per test (tests run in parallel); dispose it with `using`.

**Watch out**
- SQLite runs your mappings in tests: no SQL Server-only SQL (e.g. `HasDefaultValueSql("SYSUTCDATETIME()")`). SQLite can't `ORDER BY` or compare `decimal` columns.
- **Only Billy creates migrations**, after all configurations are merged (C4).
- Not using LocalDB? Set `IOTPLATFORM_CONNECTION` on your own machine; never commit it.

---

## 4. P1-W1-B1: TelemetryMetric + AlertRule (Neel · PR #9, fixes PR #12)

**What's done** (`Domain/Entities/`)
- `TelemetryMetric(Guid deviceAssetId, MetricType metricType, decimal value, string unit, DateTime recordedAtUtc)`: `UnitMaxLength = 20`,
  `AllowedClockSkew = 5 min` (a reading may be up to 5 minutes "in the future").
- `AlertRule(Guid deviceAssetId, string name, MetricType metricType, ComparisonOperator @operator, decimal threshold, AlertSeverity severity)`:
  `NameMaxLength = 100`, starts enabled, `Enable()` / `Disable()`, `IsTriggeredBy(metric)`.
- Ids generated inside (no `Guid? id` parameter). Tests cover every rule on valid and invalid paths.

**How to use it**
```csharp
var metric = new TelemetryMetric(deviceAssetId, MetricType.Temperature, 25.5m, "°C", DateTime.UtcNow);
var rule = new AlertRule(deviceAssetId, "High temperature", MetricType.Temperature,
                         ComparisonOperator.GreaterThan, 40m, AlertSeverity.Warning);
bool triggered = rule.IsTriggeredBy(metric);
```

**Watch out**
- `IsTriggeredBy` is true only if the rule is **enabled**, the metric is for the **same device** and **same metric type**, and the value is
  **strictly** above (`GreaterThan`) or below (`LessThan`) the threshold. **Equal = not triggered.** Null metric → `DomainValidationException`.
- Pass UTC times. Invalid values throw `DomainValidationException`.
- In real code, alert rules are created through `DeviceAsset.AddAlertRule` (B3), not `new AlertRule(...)`.

---

## 5. P1-W1-C2: MaintenanceLog (Billy · PR #11 · commits `6a99f8d`, `6fd887e`)

**What's done**
- `Domain/Entities/MaintenanceLog.cs`: one maintenance record; validated in the constructor, **immutable** afterwards.
- `Infrastructure/Persistence/Configurations/PersistenceConstants.cs`: `EnumMaxLength = 30` (internal) for every enum column.
- `MaintenanceLogTests`: 18 cases.

**How to use it**
```csharp
public MaintenanceLog(Guid deviceAssetId, MaintenanceType maintenanceType, string technician,
                      string description, DateTime performedOnUtc)
public const int TechnicianMaxLength = 100, DescriptionMaxLength = 1000;

// in EF configurations:
builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(PersistenceConstants.EnumMaxLength);
```

| Rule | Throws `DomainValidationException` when |
|---|---|
| `DeviceAssetId` | `Guid.Empty` |
| `MaintenanceType` | not a defined enum value |
| `Technician` / `Description` | null, empty, whitespace, or longer than 100 / 1000 after trimming (stored trimmed) |
| `PerformedOnUtc` | later than now (no tolerance, unlike telemetry) |

**Watch out:** pass UTC times · no setters or edit methods (history; its FK will be `Restrict`) · `LogMaintenance` + persistence come in C3.

---

## 6. P1-W1-A2: DeviceAsset aggregate (Gabriel · PR #18 · commits `e23b1c8`, `fe741a2`, `5a3b8f2`, `6b87b1f`)

**What's done**
- `Domain/Entities/DeviceAsset.cs`, aggregate root:
  - ctor `(SerialNumber, string name, DeviceType, string location, OperatingRange, DateTime installedOnUtc)`; starts `Provisioned`,
    `CreatedAtUtc = DateTime.UtcNow`; `NameMaxLength = 100`, `LocationMaxLength = 150`; private ctor for EF Core.
  - Lifecycle (`PHASE_1.md` §3.4): `static AllowedTransitions`, `static CanTransition(from, to)`, `ChangeStatus` (throws
    `InvalidStatusTransitionException(from, to)`), shortcuts `Activate`, `StartMaintenance`, `CompleteMaintenance`, `Decommission`. Same status = invalid.
  - `Rename`, `Relocate`, `UpdateOperatingRange` throw `DeviceDecommissionedException(Id)` when decommissioned (via private `EnsureNotDecommissioned()`).
  - `private readonly List<AlertRule> _alertRules`, `List<MaintenanceLog> _maintenanceLogs` → read-only `AlertRules`, `MaintenanceLogs`.
  - **Two empty marked spots** at the bottom of the class for B and C.
- `DeviceAssetTests`: 61 cases, including the full 4×4 transition table.

**How to use it**
```csharp
var device = new DeviceAsset(SerialNumber.Create("IOT-0001-PU"), "Raw Water Intake Pump 1", DeviceType.Pump,
                             "Intake Station", new OperatingRange(0, 10, "bar"), DateTime.UtcNow.AddDays(-1));
device.Activate();              // Provisioned → Active
device.StartMaintenance();      // Active → UnderMaintenance
DeviceAsset.CanTransition(DeviceStatus.Decommissioned, DeviceStatus.Active);   // false
```

**Watch out**
- **B and C: write your method only in your marked spot.** The B comment still says `(P1-W2-B2)`, but `AddAlertRule` is part of **B3** now.
  Pattern (`PHASE_1.md` §3.6): call `EnsureNotDecommissioned()`, create the child with this device's `Id`, add it to the private list, return it.
  Your two tests (valid + decommissioned) go in your own PR.
- **Don't rename `_alertRules` / `_maintenanceLogs`**: the EF configurations map them by field name.
- Serial uniqueness is **not** checked in the domain; it comes from the unique index in `DeviceAssetConfiguration` (A3).
- Test serials must match `IOT-####-AA`. MSTest 4: use `Assert.IsEmpty` / `Assert.HasCount`, not `Assert.AreEqual(n, x.Count)` (MSTEST0037 warning).

---

## 7. P1-W2-B2: Alert/Telemetry application layer (Neel · PR #17 · commit `2bac8cd`, merged early)

**What's done** (`src/IoTPlatform.Application/`, exactly `PHASE_1.md` §4.2)
- `Abstractions/Repositories/IAlertRuleRepository.cs`: `GetByIdAsync`, `GetForDeviceAsync`, `GetEnabledForMetricAsync` (no `AddAsync`: rules are added through `DeviceAsset`).
- `Abstractions/Repositories/ITelemetryMetricRepository.cs`: `AddAsync`, `AddRangeAsync`, `GetForDeviceAsync(deviceId, fromUtc, toUtc)`, `GetLatestAsync(deviceId, metricType)`.
- `DTOs/AlertRuleDto`, `DTOs/TelemetryMetricDto` (records, enums as strings) + `AlertRuleMappings` / `TelemetryMetricMappings` (`ToDto()`).
- `Services/ITelemetryService.cs`: interface only (`RecordAsync`, `GetForDeviceAsync`).
- Mapping tests: `ToDto_ValidEntity_CopiesAllFields` for both.

**How to use it:** inject the repository interfaces where needed; map with `rule.ToDto()` / `metric.ToDto()` (namespace `IoTPlatform.Application.DTOs`).

**Watch out:** no repositories, configurations, `DbSet`s or `AddAlertRule` here. All of that is **B3**.

---

## 8. Process notes

- **Git author names** for the contributions table (W4, `git log --oneline --author="<name>"`): Gabriel = `Gabriel-C`,
  Neel = `Neel Sanjaybhai Patel`, Billy = `GoDZz412` (Billy's GitHub merges show as `Billy Tran`).
- Some early commit messages are unclear (`feat(domain): sorry`, `fix`, `feat(domain)`). They're merged, so they stay. From now on use
  Conventional Commits with a real description, e.g. `test(domain): use Assert.IsEmpty in DeviceAssetTests`. They end up in the PDF.
- PR titles carry the task ID (`[P1-W2-A3] ...`), every task has a handoff, and **Billy approves every PR before it merges** (ROADMAP §4).
- Sync without git's editor template in the message: `git merge main --no-edit`.
- `docs/local/` and `CLAUDE.md` are never committed (no `git add -f`). the rest of `docs/` is committed since 2026-12-10.
