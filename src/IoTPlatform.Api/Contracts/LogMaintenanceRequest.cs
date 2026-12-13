using System.ComponentModel.DataAnnotations;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Api.Contracts;

/// <summary>Body of <c>POST /api/devices/{id}/maintenance</c> (CONTRACT §3).</summary>
/// <remarks>
/// The enum and the date are nullable + <see cref="RequiredAttribute"/> so a missing field is a 400.
/// As plain value types they would silently become <c>Inspection</c> / <c>0001-01-01</c>.
/// </remarks>
public sealed record LogMaintenanceRequest(
    [Required] MaintenanceType? MaintenanceType,
    string Technician,
    string Description,
    [Required] DateTime? PerformedOnUtc);
