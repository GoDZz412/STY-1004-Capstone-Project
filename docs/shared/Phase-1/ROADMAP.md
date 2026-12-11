# IoTPlatform Phase 1: Team Roadmap

> **Phase deadline: Friday 2026-11-06** (LMS submission). Written 2026-11-03 from `main` = `ca37b64`, updated 2026-11-04 (W1 closed). Owner: Billy (C). Roles: **A = Gabriel · B = Neel · C = Billy**.
> **This file says WHO builds WHAT, in WHICH ORDER, and HOW we work together.** *What* to build (fields, rules, signatures, EF rules) is in `PHASE_1.md`.
> **No per-task deadlines:** each member sets their own timeline (team agreement, 2026-11-04). The **order** of tasks and the phase deadline still apply.
> If something here must change, say so in the team chat first, then update this file.

## 0. How information is shared (decided 2026-11-05)

**Gabriel and Neel each receive one file: their brief** (`BRIEF_A_Gabriel.md`, `BRIEF_B_Neel.md`). It holds everything for their current task:
the exact files and signatures, the EF rules, the existing code they'll use, the team rules, and what's next. It's written to be read by the person
**and uploaded to their chatbot** (Claude.ai free, ChatGPT Go): it tells the AI to ask for real code files instead of inventing names.
Billy issues a new brief when a member starts a new task. Each member is responsible for reading it, running build and tests themselves,
and sending Billy their handoff.

**Billy keeps the full documents** (the source of truth, not sent unless asked):

| File | What it's for |
|---|---|
| `Phase-1/ROADMAP.md` (this file) | Who does what, order, team rules, progress tracker |
| `Phase-1/PHASE_1.md` | What to build: fields, rules, signatures (§3.6, §4.2), EF rules (§5.2), decisions log (§10) |
| `Phase-1/SEED_DATA_FORMAT.md` | 8 fixed devices + seed JSON format (goes into the W3 briefs) |
| `Phase-1/WAVE_<n>.md` | All handoffs of a wave + the sync-point review |
| `PROJECT_STRUCTURE.md` (in `docs/`) | Live map of the code and the guide for the current wave |
| `CLAUDE.md` (repo root) | Rules for Billy's Claude Code |

Phase 1 rule (changed 2026-12-10): `docs/` was gitignored in Phase 1. Since Phase 2, `docs/` is committed except `docs/local/`; `CLAUDE.md` stays gitignored.

## 1. Naming: Phase → Wave → PR

| Level | ID | Meaning | Example |
|---|---|---|---|
| **Phase** | `P1`, `P2`, ... | One instructor deliverable | `P1` = Core foundation |
| **Wave** | `W0`, `W1`, ... | A "small phase": everyone works in parallel, then we **stop, merge, test** at a sync point | `P1-W1` = Domain entities |
| **Sync point** | `S1`, `S2`, ... | End of a wave: all PRs merged, everyone synced and green, short call | `P1-S1` |
| **PR** | `<role><n>` | One pull request = one task; numbered per member, per phase | `C2` = Billy's 2nd PR |

- **Full task ID:** `P1-W1-C2`. Use it in the PR title, the Trello card title and the handoff heading.
- **PR title:** `[P1-W1-C2] MaintenanceLog entity + tests`
- **Handoff (one per PR, required before merging, see §4 rule 6 and §5):** a section in the wave file, e.g. `WAVE_2.md` § "P1-W2-C3"
- `docs/PROJECT_STRUCTURE.md` is a **live** snapshot of the code: update it whenever the structure changes (at the latest at each sync point).

## 2. Where we are

**Phase 1 CLOSED Fri 2026-11-06 (`main` = `0c38520`, 209/209):** all code + `blueprint/IoTPlatform-Architecture-Blueprint-Phase1.pdf` merged (#35). Billy's specs and plans are in `docs/local/Phase-1/` (not committed). **Waiting for the Phase 2 assignment.**

**Update Thu 2026-11-05 night (`main` = `cdc82c2`, 209/209, 0 warnings): ALL Phase 1 code is merged** (C4 + C5 in #33, `WAVE_3.md` §4).
Left: **S3** on Gabriel's and Neel's machines (`WAVE_3.md` §5) · contributions rows → Gabriel · **A6 PDF** (Gabriel) · final check · **LMS submission (all)**.

**Update Thu 2026-11-05 late (`main` = `a9c2e5f`, 185/185):** A4 + A5 (#30) and B4 (#31) merged (`WAVE_3.md`). Left: **Billy C4 → C5** (critical path),
**Gabriel A6** PDF (needs the final ERD after C4 + everyone's contributions row), **Neel** nothing but his contributions row. Then S3 on every machine, then submit.

### Status at W2 close (Thu 2026-11-05 evening, `main` = `71792ae`, 185/185 tests, 0 warnings)

**✅ W2 is closed (S2 "All configurations merged", `WAVE_2.md`).** A3 (#22), C3 (#24) and B3 (#26) are merged; all four tables match PHASE_1 §5.2
and the ERD draft. Only **A4** (domain diagram) is still open; it doesn't block anything. **W3 starts now** (deadline tomorrow):

| Who | Next | Brief |
|---|---|---|
| Billy (C) | **C4** `InitialCreate` migration + `AddInfrastructure` DI + ERD vs migration, then **C5** seed loader + `maintenance-logs.json` | — |
| Gabriel (A) | **A4** `blueprint/domain-model.mmd`, then **A5** `devices.json`, then the PDF draft | `BRIEF_A_Gabriel.md` (W3 version) |
| Neel (B) | **B4** `telemetry.json` + `alert-rules.json`, System Overview text in `blueprint/` | `BRIEF_B_Neel.md` (W3 version) |

Seed JSON files can be written in parallel with C4/C5 (they're plain data, format fixed in `SEED_DATA_FORMAT.md`); they only get *loaded* once C5 merges.
**No configuration changes without telling Billy** (the migration is built from them).

### Earlier status (Wed 2026-11-04 23:45, `main` = `7c2ecfe`, 152/152 tests, 0 warnings)

**✅ W1 is closed (S1 "Domain complete").** All four entities are on `main`, every one built through validated constructors, and the full
lifecycle table is tested. **W2 has started:** B2 is already merged, and the seed format is fixed.

| PR | Owner | Status |
|---|---|---|
| `P1-W0-A1` Domain foundation (`Entity`, `Guard`, enums, exceptions, value objects) | A | ✅ merged |
| `P1-W0-C1` Persistence plumbing (`IUnitOfWork`, DbContext, design-time factory, SQLite helper) | C | ✅ merged |
| `P1-W1-B1` `TelemetryMetric`, `AlertRule` (+ review fixes) | B | ✅ merged (PR #9, #12) |
| `P1-W1-C2` `MaintenanceLog`, `PersistenceConstants` | C | ✅ merged (PR #11) |
| `P1-W1-A2` `DeviceAsset` aggregate + lifecycle | A | ✅ merged (PR #18) |
| `P1-W2-B2` Alert/Telemetry application layer | B | ✅ merged (PR #17) |
| Seed data format (W2 start item) | C | ✅ `SEED_DATA_FORMAT.md` |

**Wave 1 review (Billy, at S1):**
- Domain line coverage **89%** (`Guard`, `SerialNumber`, `OperatingRange` 100%, `DeviceAsset` 98%). The uncovered lines are mostly the private EF Core
  constructors (they get covered by the W2 repository tests) and one unreachable `switch` default in `AlertRule`.
- **One real gap: `Entity` equality** (`Equals`, `GetHashCode`, `==`, `!=`) has **no tests** (38% covered). It's a domain rule ("equality by Id"),
  so A adds a small `EntityTests` in A3 (see §2.1).
- The test project has **no coverage collector**, so `dotnet test --collect:"XPlat Code Coverage"` (CLAUDE.md §6) produces nothing.
  C adds `coverlet.collector` to the test project in C3, so we can show a coverage number in the PDF.
- Not blocking, later phase: `DeviceAsset.AllowedTransitions` hands out its arrays, so code could change them; the type is fixed by the contract.
- The B marked spot in `DeviceAsset.cs` still says `(P1-W2-B2)`; `AddAlertRule` is part of **B3** now. Neel replaces the comment anyway.

**Critical path now:** **A3** (creates the `DeviceAssets` table) → B3 and C3 repository tests → **S2** (all configurations merged) → C4 migration (W3).

### 2.1 What each member does next (W2)

Everyone first: `git checkout main && git pull && git checkout <Name>-Dev && git merge main`, then `dotnet build` + `dotnet test` (152/152).
Your current task, exact signatures and rules are in your brief (`BRIEF_A_Gabriel.md` / `BRIEF_B_Neel.md`).

**Gabriel (A): free, and first in line.**
1. **A3** (merge **first** in W2: B and C need the `DeviceAssets` table for their repository tests):
   `IDeviceAssetRepository`, `DeviceAssetDto` + `DeviceAssetMappings` + mapping test, `IDeviceAssetService` (exact signatures `PHASE_1.md` §4.2);
   `DeviceAssetConfiguration` (`PHASE_1.md` §5 table + §5.2, specifics in `PROJECT_STRUCTURE.md` "W2 guide"); `DeviceAssetRepository`
   (`GetByIdAsync` loads both lists); `DbSet<DeviceAsset> DeviceAssets`; repo tests (round-trip incl. the owned range, by serial,
   duplicate serial rejected, by status, a 9–10 range on SQLite).
   **Also in A3:** `EntityTests` for equality (same Id → equal, different Id → not equal, different type → not equal, `==`/`!=`, `GetHashCode`).
2. Then **A4** `blueprint/domain-model.mmd` (Mermaid class diagram of what's on `main` after A3).
3. Later (W3) **A5** `devices.json` = the table in `SEED_DATA_FORMAT.md` §2.

**Neel (B): free to write B3 now; sync after A3 merges before opening the PR.**
1. **B3:** `DeviceAsset.AddAlertRule` in the B marked spot + 2 tests (valid, decommissioned); `AlertRuleConfiguration`, `TelemetryMetricConfiguration`
   (relationships per `PHASE_1.md` §5.2: both **Cascade**); `AlertRuleRepository`, `TelemetryMetricRepository` (the interfaces from B2);
   `DbSet`s `AlertRules`, `TelemetryMetrics`; repo tests (time window, `GetLatestAsync`, `GetEnabledForMetricAsync`).
2. Later (W3) **B4** `telemetry.json` + `alert-rules.json` per `SEED_DATA_FORMAT.md`, and the System Overview text in `blueprint/`.

**Billy (C): free to write C3 now; sync after A3 merges before opening the PR.**
1. **C3:** `DeviceAsset.LogMaintenance` in the C marked spot + 2 tests; `IMaintenanceLogRepository`, `MaintenanceLogDto` + mappings + test;
   `MaintenanceLogConfiguration` (relationship **Restrict**); `MaintenanceLogRepository`; `DbSet<MaintenanceLog> MaintenanceLogs`; repo tests;
   add `coverlet.collector` to the test project.
2. Reviews and approves every PR. At **S2**, checks every configuration against `PHASE_1.md` §5.2 before generating the migration (C4).
3. Can prepare W3 early: ERD draft, DI skeleton, seed loader skeleton.
**Why we had conflicts:** `DeviceAsset` (A) holds lists of `AlertRule` (B) and `MaintenanceLog` (C), while `AddAlertRule` (B) and
`LogMaintenance` (C) live **inside** `DeviceAsset`. The waves fix the order: **children first, then `DeviceAsset`, then the methods.**

## 3. Plan: 5 waves, W0–W4 (order matters, timing is up to each member)

**Daily rhythm:** check-in in chat (today / blocked) · open a PR when your task is done · **sync call when a wave's PRs are all merged.**

```
            W1 Domain                   W2 Persistence                   W3 Database & data                W4 Ship
A Gabriel   A2 DeviceAsset          →   A3 DeviceAsset repo, A4 diagram  A5 devices.json, PDF draft        A6 final PDF
B Neel      B1 Telemetry + Alert    →   B2 AddAlertRule+app, B3 repos    B4 seed JSON + Overview           send contributions row
C Billy     C2 MaintenanceLog       →   C3 LogMaintenance + repo         C4 migration+DI+ERD, C5 seeder    final check
                    🔄 S1                       🔄 S2                            🔄 S3                     ✅ submit by Fri 11-06
```

### W1: Domain entities (pure C#, separate files, no conflicts)

| PR | Owner | Contents |
|---|---|---|
| **C2** | C | `MaintenanceLog` + `MaintenanceLogTests` (required fields, length limits, future date, empty device Id); `PersistenceConstants.EnumMaxLength = 30` |
| **B1** | B | `TelemetryMetric` + tests (empty device Id, empty unit, 5-min skew); `AlertRule` with `Enable`/`Disable`/`IsTriggeredBy` + tests (>, <, equal = not triggered, other metric, other device, disabled) |
| **A2** | A | `DeviceAsset`: ctor + validation, `AllowedTransitions`, `CanTransition`, `ChangeStatus` + 4 shortcuts, `Rename`/`Relocate`/`UpdateOperatingRange`, `EnsureNotDecommissioned()`, both private lists + read-only properties, **2 marked empty spots** for `AddAlertRule` (B) and `LogMaintenance` (C). `DeviceAssetTests` with the **full** lifecycle table |

- **Order:** C2 and B1 first (any order), then A2. Gabriel writes and tests everything except the two lists while C2 and B1 are in progress, then syncs and adds the lists last.
- **Fallback:** if B1 or C2 is not merged when A2 is otherwise ready, A2 merges **without** that list, and its owner adds the list in their W2 PR.
- **C, after C2:** draft the seed JSON format.

> 🔄 **S1 "Domain complete":** everyone syncs → `dotnet test` green → walk through `DeviceAsset` together → handoffs for C2, B1, A2 in `WAVE_1.md`.

### W2: Application + persistence

| PR | Owner | Contents |
|---|---|---|
| **A3** | A | `IDeviceAssetRepository`, `DeviceAssetDto` + `ToDto()`, `IDeviceAssetService`; `DeviceAssetConfiguration` (PHASE_1 §5, §5.2); `DeviceAssetRepository` (`GetByIdAsync` loads both lists); `DbSet`; repo tests (round-trip, by serial, duplicate serial rejected, by status); `EntityTests` (equality, gap found at S1). **Merge first in W2:** B and C need the `DeviceAssets` table for their repo tests |
| **B2** | B | `ITelemetryMetricRepository`, `IAlertRuleRepository`, `TelemetryMetricDto`, `AlertRuleDto` + `ToDto()` + mapping tests, `ITelemetryService` (`AddAlertRule` moved to B3) |
| **C3** | C | `LogMaintenance` + tests (incl. decommissioned); `IMaintenanceLogRepository`, `MaintenanceLogDto` + `ToDto()`; `MaintenanceLogConfiguration`; `MaintenanceLogRepository`; `DbSet`; repo tests; `coverlet.collector` in the test project (gap found at S1) |
| **B3** | B | `AddAlertRule` + tests (incl. decommissioned, in A2's marked spot); `TelemetryMetricConfiguration`, `AlertRuleConfiguration`; both repositories; 2 `DbSet`s; repo tests (time window, `GetLatestAsync`, `GetEnabledForMetricAsync`) |
| **A4** | A | `blueprint/domain-model.mmd` (entities, value objects, enums, multiplicities, key methods) |

- **Start of W2:** C posts the **seed JSON format** in chat, so A and B can write their files in W3. ✅ Done: `SEED_DATA_FORMAT.md` (8 fixed devices + one sample per file).
- B2 and C3 both edit `DeviceAsset.cs`, but in **different marked spots**, so git merges them cleanly. Whoever merges second syncs first.

> 🔄 **S2 "All configurations merged":** sync → green → check every configuration against PHASE_1 §5.2 → handoffs in `WAVE_2.md`.
> **No configuration changes after S2** without telling C (the migration is built from them).

### W3: Database, seed data, diagrams

| PR | Owner | Contents |
|---|---|---|
| **C4** | C | `InitialCreate` migration, applied to LocalDB and checked in SSMS; `DependencyInjection.AddInfrastructure` (DbContext, 4 repos, `IUnitOfWork`); `blueprint/erd.mmd` checked against the migration |
| **A5** | A | `devices.json` (~8 devices, mixed types and statuses); start the PDF draft locally (no PR yet) |
| **B4** | B | `telemetry.json` (~50), `alert-rules.json` (~10), linked by `serialNumber`; System Overview text in `blueprint/` |
| **C5** | C | `JsonSeedLoader` (builds through domain methods, idempotent), `maintenance-logs.json` (~8), csproj `CopyToOutputDirectory`, `UseSeeding`/`UseAsyncSeeding`, DI registration, idempotency test |

> 🔄 **S3 "Works from a fresh clone":** on **every** machine: fresh clone → `dotnet build` → `dotnet test` →
> `dotnet ef database update --project src/IoTPlatform.Infrastructure` → tables and seed rows visible in SSMS. Fix anything broken before W4.

### W4: Ship (in this order)

| Step | Who | What |
|---|---|---|
| 1 | A, B, C | Each sends A their **Team Contributions** row: responsibilities + key commits (`git log --oneline --author="<name>"`) |
| 2 | A | **A6** merged: `blueprint/IoTPlatform-Architecture-Blueprint-Phase1.pdf` (Overview + Domain Model + ERD + Contributions) |
| 3 | all | Final check: fresh clone → build, tests, migration; ERD matches the migration; PDF complete |
| 4 | all | **Everyone submits the GitHub URL on the LMS** before the Fri 11-06 deadline (leave a buffer) |

## 4. Team rules

1. **One open PR per person.** You may code your next task locally while one is in review, but don't open the next PR until the first is merged.
2. **Sync before starting and before opening a PR:** `git checkout main && git pull && git checkout <Name>-Dev && git merge main`, then `dotnet build` + `dotnet test`.
3. **A PR needs 0 warnings and all tests green** before review.
3a. **Review:** each member **reviews their own PR** (diff vs this roadmap and `PHASE_1.md`, build, tests, handoff). **Billy checks every PR and
   approves it before it is merged into `main`.** Don't merge without Billy's approval. Post the PR + handoff in chat when it's ready.
3b. **Never commit `docs/local/` or `CLAUDE.md`** (local only, gitignored). the rest of `docs/` is committed (since 2026-12-10). Never use `git add -f`.
4. **Only edit your own files**, except your own `DbSet` line and your own marked spot in `DeviceAsset.cs`. For anything else, ask the owner.
5. **After merging, post in chat:** "Merged P1-W1-C2. Please sync."
6. **Handoff required for every task you merge.** When your task is complete and you open its PR, write its handoff (§5 template) and send it to Billy with the PR link. Billy adds it to `WAVE_<n>.md` and puts what others need into their next brief. **No handoff, no merge.** If review changes the code, update the handoff before merging.
7. **Follow the merge order.** Whoever merges second resolves small conflicts (e.g. two `DbSet` lines next to each other: keep both).
8. **Signatures and EF rules in PHASE_1 §3.6 / §5.2 are a contract.** Tell the team before changing one.
9. **Blocked for more than 1 hour?** Say so in chat right away. Don't wait for the sync call.

## 5. Every PR: description and handoff

**PR description:** what's in it · test result · how teammates use it (one example) · anything others must know · "handoff sent to Billy".

**Handoff** (written when the PR is opened, kept up to date until it merges, max ~1 page; Billy pastes it into `WAVE_<n>.md` as one section):
```markdown
# P1-W1-C2: MaintenanceLog entity
**Owner:** Billy (C) · **PR:** #8 · **Commits:** abc1234, def5678 · **Tests:** 52/52
## What's done        (files + one line each)
## How to use it      (signatures / a short example)
## Watch out          (gotchas, rules, anything not done)
## Next               (what this unblocks, who's next)
```

## 6. Progress tracker (update when a PR merges)

Status: ⬜ todo · 🟨 in progress · 🟦 in review · ✅ merged

| ID | Owner | Task | Status | Handoff |
|---|---|---|---|---|
| P1-W0-A1 | A | Domain foundation | ✅ (PR #6) | ✅ `WAVE_1.md` §2 |
| P1-W0-C1 | C | Persistence plumbing | ✅ (PR #1) | ✅ `WAVE_1.md` §3 |
| P1-W1-C2 | C | `MaintenanceLog` | ✅ (PR #11) | ✅ `WAVE_1.md` §5 |
| P1-W1-B1 | B | `TelemetryMetric`, `AlertRule` | ✅ (PR #9, fixes PR #12) | ✅ `WAVE_1.md` §4 |
| P1-W1-A2 | A | `DeviceAsset` | ✅ (PR #18) | ✅ `WAVE_1.md` §6 |
| P1-W2-A3 | A | DeviceAsset app + persistence + `EntityTests` (merge first) | ✅ (PR #22; leftovers fixed in #24) | ✅ `WAVE_2.md` §2 |
| P1-W2-B2 | B | App layer (interfaces, DTOs, mappings, `ITelemetryService`) | ✅ (PR #17) | ✅ `WAVE_1.md` §7 |
| P1-W2-C3 | C | `LogMaintenance` + persistence + coverage collector | ✅ (PR #24) | ✅ `WAVE_2.md` §3 |
| P1-W2-B3 | B | `AddAlertRule` + Telemetry/Alert persistence | ✅ (PR #26) | ✅ `WAVE_2.md` §4 |
| P1-W2-A4 | A | Domain model diagram | ✅ (PR #30, with A5) | ✅ `WAVE_3.md` §2 |
| S2 | C | All configurations checked against §5.2 | ✅ | ✅ `WAVE_2.md` §5 |
| P1-W3-C4 | C | Migration + DI + ERD | ✅ (PR #33, with C5) | ✅ `WAVE_3.md` §4 |
| P1-W3-A5 | A | `devices.json` | ✅ (PR #30) | ✅ `WAVE_3.md` §2 |
| P1-W3-B4 | B | Telemetry/alert seed JSON + System Overview | ✅ (PR #31) | ✅ `WAVE_3.md` §3 |
| P1-W3-C5 | C | Seed loader | ✅ (PR #33) | ✅ `WAVE_3.md` §4 |
| S3 | all | Fresh clone: build, test, database update | 🟨 | `WAVE_3.md` §5 |
| P1-W4-A6 | A | Final PDF | ✅ (PR #35, contributions reordered A→B→C by Billy) | n/a |
| Submit | all | LMS submission (Fri 11-06) | ⬜ | |
