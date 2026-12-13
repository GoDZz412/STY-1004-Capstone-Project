using IoTPlatform.Application.Abstractions.Repositories;
using IoTPlatform.Application.DTOs;
using IoTPlatform.Application.Exceptions;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Application.Services;

/// <summary>
/// Maintenance history of a device. New logs go through <see cref="DeviceAsset.LogMaintenance"/>,
/// so the domain validates them and refuses a decommissioned device.
/// </summary>
public sealed class MaintenanceService : IMaintenanceService
{
    private readonly IDeviceAssetRepository _devices;
    private readonly IMaintenanceLogRepository _maintenanceLogs;
    private readonly IUnitOfWork _unitOfWork;

    public MaintenanceService(
        IDeviceAssetRepository devices,
        IMaintenanceLogRepository maintenanceLogs,
        IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentNullException.ThrowIfNull(maintenanceLogs);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _devices = devices;
        _maintenanceLogs = maintenanceLogs;
        _unitOfWork = unitOfWork;
    }

    public async Task<MaintenanceLogDto> LogAsync(
        Guid deviceAssetId,
        MaintenanceType maintenanceType,
        string technician,
        string description,
        DateTime performedOnUtc,
        CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(deviceAssetId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeviceAsset), deviceAssetId);

        var log = device.LogMaintenance(maintenanceType, technician, description, performedOnUtc);

        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return log.ToDto();
    }

    public async Task<IReadOnlyList<MaintenanceLogDto>> GetForDeviceAsync(
        Guid deviceAssetId,
        CancellationToken cancellationToken = default)
    {
        _ = await _devices.GetByIdAsync(deviceAssetId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeviceAsset), deviceAssetId);

        var logs = await _maintenanceLogs.GetForDeviceAsync(deviceAssetId, cancellationToken);

        return logs.Select(log => log.ToDto()).ToList();
    }
}
