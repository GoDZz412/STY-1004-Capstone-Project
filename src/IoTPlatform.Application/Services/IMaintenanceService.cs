using IoTPlatform.Application.DTOs;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Application.Services;

/// <summary>
/// Maintenance history use cases (contract from B07; implemented in B03).
/// </summary>
public interface IMaintenanceService
{
    /// <summary>
    /// Logs maintenance through <c>DeviceAsset.LogMaintenance</c>, so the domain refuses a decommissioned device.
    /// Throws <c>NotFoundException</c> for an unknown device.
    /// </summary>
    Task<MaintenanceLogDto> LogAsync(
        Guid deviceAssetId,
        MaintenanceType maintenanceType,
        string technician,
        string description,
        DateTime performedOnUtc,
        CancellationToken cancellationToken = default);

    /// <summary>All logs of one device, newest first. Throws <c>NotFoundException</c> for an unknown device.</summary>
    Task<IReadOnlyList<MaintenanceLogDto>> GetForDeviceAsync(
        Guid deviceAssetId,
        CancellationToken cancellationToken = default);
}
