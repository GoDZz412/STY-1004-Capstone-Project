# Phase 1, Wave 3: what was built and how to use it

> **One file for all W3 handoffs** (same format as `WAVE_2.md`). Kept by Billy (C). A4 (planned in W2) merged together with A5, so it's here.
> Base: `main` = `0a20c3f` (185/185). The raw handoffs are merged into this file.

## Contents
1. Status
2. P1-W2-A4 + P1-W3-A5: domain model diagram + `devices.json` (Gabriel)
3. P1-W3-B4: seed telemetry + alert rules + System Overview (Neel)
4. P1-W3-C4 + P1-W3-C5: migration, `AddInfrastructure`, seed loader (Billy)
5. S3: works from a fresh clone (everyone)

---

## 1. Status

| Task | Owner | State | PR | Tests |
|---|---|---|---|---|
| W2-A4 + W3-A5 | Gabriel | ✅ merged | #30 | 185 (no code) |
| W3-B4 | Neel | ✅ merged | #31 | 185 (no code) |
| W3-C4 + W3-C5 | Billy | ✅ merged | #33 | +24 → **209** |
| S3 | all | ⬜ each member runs §5 | | |

**All Phase 1 code is on `main` = `cdc82c2`: build 0 warnings, 209/209.** Left: S3 on each machine, PDF (A6), LMS submission.

---

## 2. P1-W2-A4 + P1-W3-A5 (Gabriel · PR #30, ✅ merged)

**Commits:** `28472e9` (empty placeholder file, same message as the next one), `158bd88` (domain diagram), `0e390a7` (devices.json).
**For the contributions table cite `158bd88` and `0e390a7`.**

### What's done
| File | Content |
|---|---|
| `blueprint/domain-model.mmd` | Mermaid `classDiagram`: `Entity` + 4 entities (public members, key methods, static `CanTransition`), 2 value objects, 6 enums; inheritance, composition (`AlertRules`, `MaintenanceLogs`, `SerialNumber`, `OperatingRange`), `TelemetryMetric` linked by `DeviceAssetId` only, dashed enum usage links |
| `src/IoTPlatform.Infrastructure/Seeding/Data/devices.json` | the 8 devices of `SEED_DATA_FORMAT.md` §2, UTF-8 without BOM |

### Review (Billy)
- Diagram checked member-by-member against the domain code on `main`: matches. Mermaid syntax valid.
- `devices.json` checked field-by-field against the seed table by script: 0 problems.
- PR title fixed to the task ID before merge. Handoff fixes: no PR number, commit messages instead of hashes, "expected 185/185".

### Watch out
- For the PDF, export the diagram from mermaid.live (SVG/PNG). The `.mmd` must start with `classDiagram` (no code fence).

---

## 3. P1-W3-B4 (Neel · PR #31, ✅ merged)

**Commits:** `822146e` (seed data), `123ed1a` (System Overview).

### What's done
| File | Content |
|---|---|
| `Seeding/Data/alert-rules.json` | 10 rules: 7 `GreaterThan`, 3 `LessThan`; 4 Critical, 5 Warning, 1 Info; 1 disabled (`IOT-0008-PU`) |
| `Seeding/Data/telemetry.json` | 50 readings: 8 each for the 6 Active/UnderMaintenance devices, 2 old (2025) for `IOT-0008-PU`, none for the Provisioned sensor; 9 readings breach an enabled rule (demo alarms) |
| `blueprint/system-overview.md` | PDF section 1: problem statement, stakeholder table, platform scope, Phase 1 vs later phases |

### Review (Billy)
- Validated by script against `SEED_DATA_FORMAT.md` and the domain rules (serials, enums, units per metric, lengths, past dates after install, no duplicates): 0 problems.
- PR title fixed to the task ID before merge. Handoff fix: PR number was "Pending" (#31).

### Watch out
- The files are only copied to the build output and loaded once C5 merges; C5's test loads all 4 real seed files. ✅ They load cleanly.

---

## 4. P1-W3-C4 + P1-W3-C5 (Billy · PR #33, ✅ merged)

**Commits:** `a2991a4` (migration + guard test), `472d2ec` (DI), `36d260f` (seed loader). Build 0 warnings · tests **209/209** (185 + 24).

### What's done
| File | Content |
|---|---|
| `Persistence/Migrations/…_InitialCreate.cs` + snapshot | the 4 tables, 3 FKs (Cascade, Cascade, Restrict = NO ACTION), 6 indexes, 2 CAST check constraints. **Matches `blueprint/erd.mmd`** (checked line by line and in the LocalDB catalog) |
| `tests/.../MigrationTests.cs` | `Model_ComparedWithLatestMigration_HasNoPendingChanges`: red if a configuration changes without a new migration |
| `DependencyInjection.cs` | `AddInfrastructure(services, connectionString)`: SQL Server DbContext; `IUnitOfWork` = the same scoped DbContext; 4 repositories (scoped); `JsonSeedLoader` (singleton); blank connection string → `ArgumentException` |
| `Seeding/JsonSeedLoader.cs` + `SeedRecords.cs` | `SeedAsync` / `Seed`: idempotent; builds through ctors, `AddAlertRule` (+ `Disable`), `LogMaintenance`, then lifecycle steps; one save; bad record → `InvalidOperationException` naming file + record + serial |
| `Seeding/Data/maintenance-logs.json` | 8 logs (incl. commissioning check on the Provisioned sensor and the repair before decommissioning `IOT-0008-PU`) |
| `.csproj`, `DesignTimeDbContextFactory.cs` | JSON copied next to the DLL; `UseSeeding` / `UseAsyncSeeding` → `database update` also seeds |
| Tests | `DependencyInjectionTests` (10), `JsonSeedLoaderTests` (13, on the **real** team files) |

### How to use it
```powershell
dotnet ef database update --project src/IoTPlatform.Infrastructure   # tables + 8 devices, 10 rules, 8 logs, 50 readings
```
```csharp
services.AddInfrastructure(connectionString);    // later phases (Web API)
```

### Watch out
- Seed files are found in `Seeding/Data` next to `IoTPlatform.Infrastructure.dll`, not `AppContext.BaseDirectory` (that is the EF tool's folder under `dotnet ef`). PHASE_1 §5.1 updated.
- Seeding only runs on an **empty** database. To reload: `dotnet ef database drop --force --project src/IoTPlatform.Infrastructure`, then `database update`.
- New schema change = new migration (Billy), never edit `InitialCreate`.

---

## 5. S3: works from a fresh clone (each member, on their own machine)

```powershell
git clone https://github.com/GoDZz412/STY-1004-Capstone-Project.git S3-check
cd S3-check
dotnet build                     # 0 warnings
dotnet test                      # 209/209
dotnet tool install --global dotnet-ef --version 10.0.14   # only if `dotnet ef` is missing
dotnet ef database drop --force --project src/IoTPlatform.Infrastructure   # only if an old IoTPlatformDb exists
dotnet ef database update --project src/IoTPlatform.Infrastructure
```
SSMS → `(localdb)\MSSQLLocalDB` → `IoTPlatformDb`: `DeviceAssets` 8, `AlertRules` 10, `MaintenanceLogs` 8, `TelemetryMetrics` 50.
Not on LocalDB: set `IOTPLATFORM_CONNECTION` first (never commit it).

| Member | build | test | database update + rows | Notes |
|---|---|---|---|---|
| Billy | ✅ | ✅ 209 | ✅ 8/10/8/50 on the working copy | fresh-clone run still to do |
| Gabriel | ⬜ | ⬜ | ⬜ | |
| Neel | ⬜ | ⬜ | ⬜ | |
