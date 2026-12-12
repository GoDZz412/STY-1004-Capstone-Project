# Phase 1, Wave 2: what was built and how to use it

> **One file for all W2 handoffs** (same format as `WAVE_1.md`). Kept by Billy (C); each section is added when the PR is reviewed and updated when it merges.
> Base: `main` = `7c2ecfe` (152/152). B2 was merged early and is in `WAVE_1.md` §7.
> **Closed 2026-11-05:** A3, C3, B3 merged → `main` = `71792ae`, **185/185 tests, 0 warnings**. A4 (domain diagram) still open, it doesn't block W3.

## Contents
1. Status
2. P1-W2-A3: DeviceAsset application layer + persistence (Gabriel)
3. P1-W2-C3: LogMaintenance + maintenance persistence (Billy)
4. P1-W2-B3: AddAlertRule + alert/telemetry persistence (Neel)
5. S2 review: all four configurations

---

## 1. Status

| Task | Owner | State | PR | Tests |
|---|---|---|---|---|
| W2-A3 | Gabriel | ✅ merged (leftovers tidied by Billy in C3, `f72e33f`) | #22 (replaces #21) | +17 → 169 |
| W2-C3 | Billy | ✅ merged | #24 | +8 → 177 |
| W2-B3 | Neel | ✅ merged (formatting tidied by Billy after merge) | #26 | +8 → 185 |
| W2-A4 | Gabriel | ⬜ not started (`blueprint/domain-model.mmd`) | | |

---

## 2. P1-W2-A3: DeviceAsset application layer + persistence (Gabriel · PR #22, ✅ merged)

**Commits:** `7d2b48b`, `bc098db` (moves `IDeviceAssetRepository` into `Repositories/`, same message), `890afe2`, `51260df`, `179284b`, `931e12f`,
`d0ad85d`, `502849a`, `3e810d2` (review fixes). Build 0 warnings · tests **169/169** (152 + 17).

### What's done
| File | Content |
|---|---|
| `Application/Abstractions/Repositories/IDeviceAssetRepository.cs` | `GetByIdAsync` (includes `AlertRules` + `MaintenanceLogs`), `GetBySerialNumberAsync`, `ListAsync` (by `Name`), `ListByStatusAsync` (by `Name`), `ExistsBySerialNumberAsync`, `AddAsync`, `Update`, `Remove` |
| `Application/Services/IDeviceAssetService.cs` | interface only: `RegisterAsync`, `GetByIdAsync`, `ChangeStatusAsync` |
| `Application/DTOs/DeviceAssetDto.cs` + `DeviceAssetMappings.cs` | 11-field record; enums as text, serial as `.Value`, range flattened to `OperatingMin/Max/Unit` |
| `Infrastructure/Persistence/Configurations/DeviceAssetConfiguration.cs` | table `DeviceAssets`; serial converter + unique `IX_DeviceAssets_SerialNumber`; enums as strings (30); index on `Status`; owned `OperatingRange` → `OperatingMin`, `OperatingMax` (18,4), `OperatingUnit` (20); check constraints with `CAST(... AS REAL)`; field access for both navigations; **no relationships** (children own them) |
| `Infrastructure/Repositories/DeviceAssetRepository.cs` | EF implementation; `Update` only marks the device itself (see Watch out) |
| `IoTPlatformDbContext.cs` | `DbSet<DeviceAsset> DeviceAssets` |
| Tests | `DeviceAssetMappingsTests` (1), `DeviceAssetRepositoryTests` (9, incl. duplicate serial → `DbUpdateException` and the 9–10 range that proves the CAST), `EntityTests` (7, closes the S1 gap) |

### How to use it
```csharp
using var db = SqliteTestDatabase.Create();            // DeviceAssets table now exists
db.Context.Add(device);                                 // or new DeviceAssetRepository(db.Context).AddAsync(device)
await db.Context.SaveChangesAsync();                    // saving is IUnitOfWork's job, never the repository's
using var read = db.CreateNewContext();
var loaded = await new DeviceAssetRepository(read).GetByIdAsync(device.Id);   // with AlertRules + MaintenanceLogs
```

### Watch out (B3, C3)
- Relationships to `AlertRule` / `MaintenanceLog` are **not** configured here: `AlertRuleConfiguration` / `MaintenanceLogConfiguration` own them (§5.2).
- Don't rename `_alertRules` / `_maintenanceLogs`: EF maps them by name.
- Add your `DbSet` on its own line in `IoTPlatformDbContext`.
- `Update()` deliberately avoids `DbSet.Update()`: that walks the graph and would mark **new** children (domain-generated Ids) as `Modified`
  instead of `Added`, so the save would fail. For a tracked device you don't need `Update()` at all: change it and call `SaveChangesAsync()`.

### Review (Billy)
- PR #21: 3 fixes requested (service in the wrong folder, `IoTPlatformDbContext.cs` re-indented, leftover `// <-- check` chatbot comments).
- PR #22 (`3e810d2`): ✅ service moved to `Services/`; ✅ comments removed from the service.
  ❌ **`IoTPlatformDbContext.cs` is still indented 4 extra spaces on every line** (commit message says "tidy DbContext", but the file wasn't touched);
  ❌ **`// <-- check` comments still in `IDeviceAssetRepository.cs`**; ⚠️ the useful comment explaining `Update()` was removed (please put it back).
- Handoff file corrections: PR # / test count were blank, commit table missed `bc098db` and `3e810d2`, DbContext described as "one `using` + one line" (true only after the fix).
- Merged as-is (Billy's call, to keep the critical path moving). The 3 ❌/⚠️ items were fixed by Billy in `f72e33f`, part of C3 (PR #24).

---

## 3. P1-W2-C3: LogMaintenance + maintenance persistence (Billy · PR #24, ✅ merged)

**Commits:** `6ca2069` (LogMaintenance + coverlet), `ea6952b` (app layer), `f53911a` (ERD draft), `f72e33f` (A3 tidy-up), `b38e187` (configuration +
repository), `1e40442` (ERD delete rule). Build 0 warnings · tests **177/177** (169 + 8).

### What's done
| File | Content |
|---|---|
| `Domain/Entities/DeviceAsset.cs` (C marked spot) | `LogMaintenance(type, technician, description, performedOnUtc)`: checks not decommissioned, creates the log with this device's Id, adds it, returns it |
| `Application/Abstractions/Repositories/IMaintenanceLogRepository.cs` | `GetByIdAsync`, `GetForDeviceAsync` (newest first); **no `AddAsync`**, logs are added only through `LogMaintenance` |
| `Application/DTOs/MaintenanceLogDto.cs` + `MaintenanceLogMappings.cs` | 6-field record, enum as text, `ToDto()` |
| `Infrastructure/Persistence/Configurations/MaintenanceLogConfiguration.cs` | table `MaintenanceLogs`; enum as string (30); `Technician` 100, `Description` 1000; `datetime2`; index `(DeviceAssetId, PerformedOnUtc)`; FK → `DeviceAssets` **Restrict** |
| `Infrastructure/Repositories/MaintenanceLogRepository.cs` | EF implementation |
| `IoTPlatformDbContext.cs` | `DbSet<MaintenanceLog> MaintenanceLogs` |
| `tests/IoTPlatform.UnitTests.csproj` | `coverlet.collector` 6.0.4 → `dotnet test --collect:"XPlat Code Coverage"` now produces a report (S1 gap closed) |
| `blueprint/erd.mmd` | ERD draft for all 4 tables (checked against the generated SQL; final check against the migration in C4) |
| Tests | `DeviceAssetMaintenanceTests` (2), `MaintenanceLogMappingsTests` (1), `MaintenanceLogRepositoryTests` (5, incl. delete-device-with-logs → `DbUpdateException`) |

### How to use it
```csharp
var log = device.LogMaintenance(MaintenanceType.Repair, "Jane Doe", "Replaced the impeller", performedOnUtc);
await unitOfWork.SaveChangesAsync();                          // the log is saved with its device
var history = await maintenanceLogRepository.GetForDeviceAsync(device.Id);   // newest first
```

### Watch out
- **A device with maintenance history can't be deleted** (Restrict; SQL Server writes it as `ON DELETE NO ACTION`). Decommission it instead.
- `LogMaintenance` throws `DeviceDecommissionedException` on a decommissioned device.

---

## 4. P1-W2-B3: AddAlertRule + alert/telemetry persistence (Neel · PR #26, ✅ merged)

**Commit:** `b3fdbe8`. Build 0 warnings · tests **185/185** (177 + 8).

### What's done
| File | Content |
|---|---|
| `Domain/Entities/DeviceAsset.cs` (B marked spot) | `AddAlertRule(name, metricType, @operator, threshold, severity)`: checks not decommissioned, creates the rule with this device's Id, adds it, returns it |
| `.../Configurations/AlertRuleConfiguration.cs` | table `AlertRules`; `Name` 100; 3 enums as strings (30); `Threshold` (18,4); index `(DeviceAssetId, MetricType)`; FK **Cascade** |
| `.../Configurations/TelemetryMetricConfiguration.cs` | table `TelemetryMetrics`; enum as string; `Value` (18,4); `Unit` 20; `datetime2`; indexes `(DeviceAssetId, RecordedAtUtc)` and `(DeviceAssetId, MetricType)`; FK **Cascade** (no navigation on `DeviceAsset`) |
| `Infrastructure/Repositories/AlertRuleRepository.cs` | `GetByIdAsync`; `GetForDeviceAsync` (by `Name`); `GetEnabledForMetricAsync` |
| `Infrastructure/Repositories/TelemetryMetricRepository.cs` | `AddAsync`, `AddRangeAsync` (no save); `GetForDeviceAsync` (window **inclusive** both ends, oldest first); `GetLatestAsync` (or null) |
| `IoTPlatformDbContext.cs` | `DbSet`s `AlertRules`, `TelemetryMetrics` (all 4 now present) |
| Tests | `DeviceAssetAlertRuleTests` (2), `AlertRuleRepositoryTests` (3), `TelemetryMetricRepositoryTests` (3) |

### How to use it
```csharp
var rule = device.AddAlertRule("High pressure", MetricType.Pressure, ComparisonOperator.GreaterThan, 9m, AlertSeverity.Critical);
await telemetryRepository.AddRangeAsync(readings);           // adds only
await unitOfWork.SaveChangesAsync();                          // saving is IUnitOfWork's job
var window = await telemetryRepository.GetForDeviceAsync(device.Id, fromUtc, toUtc);   // includes fromUtc and toUtc
```

### Watch out
- Deleting a device deletes its alert rules and telemetry (Cascade), **but** fails if it has maintenance logs (Restrict, §3).
- Telemetry is a separate aggregate: there is no `device.TelemetryMetrics` list; query it through the repository.

### Review (Billy)
- Matches the brief and PHASE_1 §5.2; generated SQL matches `blueprint/erd.mmd`. Approved and merged.
- Fixed after merge by Billy (formatting only): `AddAlertRule` indentation, `using` order and blank line in `IoTPlatformDbContext.cs`, missing final newlines.
- PR title didn't use the task ID (`[P1-W2-B3] ...`): please use it next time (contributions table).
- Not changed: `AlertRuleRepositoryTests` uses `DateTime.UtcNow.AddDays(-30)` instead of a fixed date (works, harmless).

---

## 5. S2 review: all four configurations (Billy, 2026-11-05)

Checked with `dotnet ef dbcontext script` on `main` = `71792ae` against PHASE_1 §5 / §5.2 and `blueprint/erd.mmd`:

| Table | Ids never generated | Enums as nvarchar(30) | Decimals (18,4) | datetime2 | Indexes | FK / delete |
|---|---|---|---|---|---|---|
| `DeviceAssets` | ✅ | ✅ | ✅ + 2 CAST check constraints | ✅ | ✅ unique serial, Status | (parent) |
| `TelemetryMetrics` | ✅ | ✅ | ✅ | ✅ | ✅ both | ✅ Cascade |
| `AlertRules` | ✅ | ✅ | ✅ | n/a | ✅ | ✅ Cascade |
| `MaintenanceLogs` | ✅ | ✅ | n/a | ✅ | ✅ | ✅ Restrict (NO ACTION) |

✅ **S2 passed.** From now on, **no configuration changes without telling Billy**: the `InitialCreate` migration (C4) is built from them.
