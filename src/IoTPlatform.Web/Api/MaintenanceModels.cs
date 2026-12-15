namespace IoTPlatform.Web.Api;

// The Web project does not reference Application, so the maintenance shapes are mirrored here (CONTRACT §6).
// The maintenance type travels as a string, like every enum in the API.

/// <summary>Response of the maintenance endpoints (mirrors MaintenanceLogDto).</summary>
public sealed record MaintenanceLogDto(
    Guid Id,
    Guid DeviceAssetId,
    string MaintenanceType,
    string Technician,
    string Description,
    DateTime PerformedOnUtc);

/// <summary>Body of POST /api/devices/{id}/maintenance.</summary>
public sealed record LogMaintenanceRequest(
    string MaintenanceType,
    string Technician,
    string Description,
    DateTime PerformedOnUtc);

/// <summary>The values of IoTPlatform.Domain.Enums.MaintenanceType, with labels for the page.</summary>
public static class MaintenanceTypes
{
    public static readonly IReadOnlyList<string> All = ["Inspection", "Repair", "PartReplacement", "Calibration"];

    public static string Label(string maintenanceType) => maintenanceType switch
    {
        "PartReplacement" => "Part replacement",
        _ => maintenanceType,
    };
}
