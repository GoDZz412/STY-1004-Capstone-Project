using System.Globalization;

namespace IoTPlatform.Web.Api;

// The Web project does not reference Domain or Application, so the device shapes are mirrored here
// (CONTRACT §6). Enums travel as strings, like the API.

/// <summary>Mirrors IoTPlatform.Domain.Enums.DeviceStatus.</summary>
public enum DeviceStatus
{
    Provisioned,
    Active,
    UnderMaintenance,
    Decommissioned,
}

/// <summary>Mirrors IoTPlatform.Domain.Enums.DeviceType.</summary>
public enum DeviceType
{
    Sensor,
    Pump,
    Motor,
    Compressor,
    Gateway,
}

/// <summary>Response of the devices endpoints (mirrors DeviceAssetDto).</summary>
public sealed record DeviceDto(
    Guid Id,
    string SerialNumber,
    string Name,
    DeviceType DeviceType,
    string Location,
    DeviceStatus Status,
    decimal OperatingMin,
    decimal OperatingMax,
    string OperatingUnit,
    DateTime InstalledOnUtc,
    DateTime CreatedAtUtc)
{
    public string OperatingRangeText =>
        string.Create(CultureInfo.InvariantCulture, $"{OperatingMin:0.####} to {OperatingMax:0.####} {OperatingUnit}");

    public string InstalledOnText => InstalledOnUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public string CreatedAtText => CreatedAtUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
}

/// <summary>Body of POST /api/devices.</summary>
public sealed record RegisterDeviceRequest(
    string SerialNumber,
    string Name,
    DeviceType DeviceType,
    string Location,
    decimal OperatingMin,
    decimal OperatingMax,
    string OperatingUnit,
    DateTime InstalledOnUtc);

/// <summary>Body of POST /api/devices/{id}/status.</summary>
public sealed record ChangeStatusRequest(DeviceStatus Status);