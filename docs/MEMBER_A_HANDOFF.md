# Member A: Foundation Handoff

**Branch:** `feature/a-foundation` · **Scope:** Domain foundation (everything B and C depend on)

## What is done

| Area | Files (`src/IoTPlatform.Domain/`) |
|---|---|
| Base class | `Common/Entity.cs`: `Guid Id`, equality by Id and type |
| Helpers | `Common/Guard.cs`: shared validation (internal) |
| Enums | `DeviceStatus`, `DeviceType`, `MetricType`, `AlertSeverity`, `ComparisonOperator`, `MaintenanceType` |
| Exceptions | `DomainException` (base), `DomainValidationException`, `InvalidSerialNumberException`, `InvalidOperatingRangeException`, `InvalidStatusTransitionException`, `DeviceDecommissionedException` |
| Value objects | `SerialNumber` (`IOT-####-AA`), `OperatingRange` (`Min >= 0`, `Max > Min`, unit required) |
| Tests | `SerialNumberTests`, `OperatingRangeTests` |

**Not done yet:** `DeviceAsset` and its Application/Infrastructure pieces (next PR: `feature/a-device-asset`).

## How to use it

**Entities** inherit from `Entity`:
```csharp
public sealed class AlertRule : Entity
{
    private AlertRule() { }                      // for EF Core
    public AlertRule(Guid deviceAssetId, string name /* ... */) : base(Guid.NewGuid())
    {
        DeviceAssetId = Guard.NotEmpty(deviceAssetId, nameof(DeviceAssetId));
        Name = Guard.RequiredText(name, nameof(Name), 100);
    }
}
```

**`Guard`** (usable from any class inside the Domain project):

| Method | Use for |
|---|---|
| `RequiredText(value, field, maxLength)` | Required, trimmed string, 1..max chars (returns trimmed value) |
| `NotEmpty(guid, field)` | FK Guids that must not be `Guid.Empty` |
| `NotInFuture(dateUtc, field, tolerance?)` | Dates; use `TimeSpan.FromMinutes(5)` for telemetry clock skew |
| `Defined(enumValue, field)` | Reject undefined enum values |
| `Required(obj, field)` | Required reference types |

All throw `DomainValidationException`.

**Value objects:**
```csharp
var serial = SerialNumber.Create("iot-0042-px");     // trims, upper-cases, validates -> "IOT-0042-PX"
var range  = new OperatingRange(0m, 100m, "°C");
range.Contains(50m);                                 // inclusive on both ends
```
EF conversion for serials: `.HasConversion(s => s.Value, v => SerialNumber.Create(v))`.

## Rules for B and C

- **Throw only domain exceptions** (`DomainValidationException` or the specific ones). Do not throw `ArgumentException` for business rules.
- **Do not edit** my files in `Common/`, `Enums/`, `Exceptions/`, `ValueObjects/`. Ask me if something is missing.
- **EF configurations:** set `builder.Property(x => x.Id).ValueGeneratedNever();`. Without it, adding a child with a preset Guid to a loaded device fails with a concurrency error at `SaveChanges`.
- **Enums in the database:** `.HasConversion<string>().HasMaxLength(30)`.
- **`DeviceAsset` hooks** (arrive in my second PR): `AddAlertRule` (B) and `LogMaintenance` (C) will call `EnsureNotDecommissioned()` and then add to the private list.

## Open question

Is `Min >= 0` the right reading of "positive range", or only `Max > Min`? Pending instructor confirmation. Changing it is a one-line fix in `OperatingRange` plus its tests.
