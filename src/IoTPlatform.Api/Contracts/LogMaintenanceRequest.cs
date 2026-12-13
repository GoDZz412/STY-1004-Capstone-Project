using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Api.Contracts;

/// <summary>Body of <c>POST /api/devices/{id}/maintenance</c> (CONTRACT §3).</summary>
public sealed record LogMaintenanceRequest(
    MaintenanceType MaintenanceType,
    string Technician,
    string Description,
    DateTime PerformedOnUtc);
