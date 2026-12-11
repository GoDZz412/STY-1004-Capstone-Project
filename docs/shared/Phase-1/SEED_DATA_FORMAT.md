# Phase 1 seed data format (team contract)

> Set 2026-11-04 by Billy (C). Used by **A5** (`devices.json`, Gabriel), **B4** (`telemetry.json`, `alert-rules.json`, Neel),
> **C5** (`maintenance-logs.json` + `JsonSeedLoader`, Billy). Scenario: the water treatment plant (`PHASE_1.md` §2).
> Files live in `src/IoTPlatform.Infrastructure/Seeding/Data/` (they *are* committed; C5 adds `CopyToOutputDirectory`).

## 1. General rules

- Each file is a JSON **array of objects**. Property names are **camelCase**.
- Records link to their device by **`serialNumber`** (never by Id). It must be one of the 8 serials below.
- **Enums are strings**, spelled exactly like the C# value: `"UnderMaintenance"`, `"GreaterThan"`, `"PartReplacement"`.
- **Dates:** ISO 8601 UTC with `Z`, e.g. `"2026-10-15T08:30:00Z"`. Use **fixed dates in the past** (Sept–Oct 2026), never "now".
- **Numbers** are plain JSON numbers (`7.25`, not `"7.25"`), at most 4 decimals.
- Every value must pass the domain rules (`PHASE_1.md` §3), because the loader builds everything through the constructors and methods.
  Text limits: device name 100, location 150, unit 20, alert-rule name 100, technician 100, description 1000.

## 2. The 8 devices (fixed: everyone uses exactly these)

| Serial | Name | `deviceType` | Location | Range (`min`–`max` `unit`) | `status` | `installedOnUtc` |
|---|---|---|---|---|---|---|
| `IOT-0001-PU` | Raw Water Intake Pump 1 | `Pump` | Intake Station | 0–10 `bar` | `Active` | 2025-03-10T09:00:00Z |
| `IOT-0002-PU` | Filter Feed Pump 2 | `Pump` | Filtration Building | 0–8 `bar` | `UnderMaintenance` | 2025-03-12T09:00:00Z |
| `IOT-0003-MO` | Clarifier Drive Motor | `Motor` | Clarifier Basin A | 0–85 `°C` | `Active` | 2025-05-20T10:00:00Z |
| `IOT-0004-CO` | Aeration Blower Compressor | `Compressor` | Aeration Basin | 0–12 `bar` | `Active` | 2025-06-02T10:00:00Z |
| `IOT-0005-SE` | Treated Water Flow Meter | `Sensor` | Outlet Channel | 0–500 `m³/h` | `Active` | 2025-08-15T11:00:00Z |
| `IOT-0006-SE` | Chemical Store Humidity Sensor | `Sensor` | Chemical Storage Room | 10–80 `%` | `Provisioned` | 2026-10-28T14:00:00Z |
| `IOT-0007-GW` | Plant Network Gateway | `Gateway` | Control Room | 11–13 `V` | `Active` | 2025-02-01T08:00:00Z |
| `IOT-0008-PU` | Old Backwash Pump | `Pump` | Filtration Building | 0–6 `bar` | `Decommissioned` | 2019-04-05T09:00:00Z |

The last two letters of the serial show the type: `PU` pump, `MO` motor, `CO` compressor, `SE` sensor, `GW` gateway.

**Main metric per device** (use it for most readings and rules, with the same unit as the range):
pumps and compressor → `Pressure` (`bar`) · motor → `Temperature` (`°C`) · flow meter → `FlowRate` (`m³/h`) ·
humidity sensor → `Humidity` (`%`) · gateway → `Voltage` (`V`). Pumps, the motor and the compressor may also report `Vibration` (`mm/s`).

## 3. File formats (one sample each)

**`devices.json`** (A5, 8 objects: the table above)
```json
[
  {
    "serialNumber": "IOT-0001-PU",
    "name": "Raw Water Intake Pump 1",
    "deviceType": "Pump",
    "location": "Intake Station",
    "operatingRange": { "min": 0, "max": 10, "unit": "bar" },
    "installedOnUtc": "2025-03-10T09:00:00Z",
    "status": "Active"
  }
]
```

**`telemetry.json`** (B4, ~50 objects)
```json
[
  {
    "serialNumber": "IOT-0001-PU",
    "metricType": "Pressure",
    "value": 6.85,
    "unit": "bar",
    "recordedAtUtc": "2026-10-30T08:00:00Z"
  }
]
```
- Spread readings over the `Active` and `UnderMaintenance` devices (several per device, a few hours apart, late Oct 2026).
- `IOT-0006-SE` (Provisioned) has **no** readings. `IOT-0008-PU` may have a few old ones (before 2026).
- Include **a few readings that break an alert rule** (e.g. pump pressure 9.6 bar against a "> 9" rule), so `IsTriggeredBy` has real cases.

**`alert-rules.json`** (B4, ~10 objects)
```json
[
  {
    "serialNumber": "IOT-0001-PU",
    "name": "Intake pump high pressure",
    "metricType": "Pressure",
    "operator": "GreaterThan",
    "threshold": 9.0,
    "severity": "Critical",
    "isEnabled": true
  }
]
```
- Mix `GreaterThan` / `LessThan` and all three severities. Thresholds should sit inside or near the device's operating range.
- At least **one disabled rule** (`"isEnabled": false`, e.g. on `IOT-0008-PU`). The loader calls `Disable()` for it.

**`maintenance-logs.json`** (C5, ~8 objects)
```json
[
  {
    "serialNumber": "IOT-0002-PU",
    "maintenanceType": "Repair",
    "technician": "Maria Lopez",
    "description": "Replaced worn mechanical seal after pressure drop alarm.",
    "performedOnUtc": "2026-10-29T13:30:00Z"
  }
]
```
- `performedOnUtc` must be **after the device's `installedOnUtc`** and in the past.

## 4. How the loader reads it (so authors don't trip it)

1. Does nothing if `DeviceAssets` already has rows (idempotent).
2. For each device: create it (`Provisioned`), add **its alert rules** (`AddAlertRule`, then `Disable()` when `isEnabled` is false) and **its maintenance logs**
   (`LogMaintenance`), **then** move it to its target `status` through allowed steps:
   `Active` = Activate · `UnderMaintenance` = Activate → StartMaintenance · `Decommissioned` = Decommission.
   So a decommissioned device can still have rules and history.
3. Telemetry is created separately (`new TelemetryMetric(device.Id, ...)`).
4. An unknown `serialNumber`, a misspelled enum or an invalid value **stops seeding** with an error naming the file and the record.
   Check your file by running the seeder (C5) or `dotnet test` once the idempotency test exists.
