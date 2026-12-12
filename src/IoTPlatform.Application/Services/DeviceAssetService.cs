using IoTPlatform.Application.Abstractions.Repositories;
using IoTPlatform.Application.DTOs;
using IoTPlatform.Application.Exceptions;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;
using IoTPlatform.Domain.ValueObjects;

namespace IoTPlatform.Application.Services;

/// <summary>
/// Orchestrates device use cases: loads, calls the domain, saves. Business rules live in the domain.
/// </summary>
public sealed class DeviceAssetService : IDeviceAssetService
{
    private readonly IDeviceAssetRepository _devices;
    private readonly IUnitOfWork _unitOfWork;

    public DeviceAssetService(IDeviceAssetRepository devices, IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _devices = devices;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeviceAssetDto> RegisterAsync(string serialNumber, string name, DeviceType deviceType,
        string location, decimal operatingMin, decimal operatingMax, string operatingUnit, DateTime installedOnUtc,
        CancellationToken cancellationToken = default)
    {
        var serial = SerialNumber.Create(serialNumber);

        if (await _devices.ExistsBySerialNumberAsync(serial, cancellationToken))
            throw new ConflictException($"A device with serial number '{serial.Value}' is already registered.");

        var range = new OperatingRange(operatingMin, operatingMax, operatingUnit);
        var device = new DeviceAsset(serial, name, deviceType, location, range, installedOnUtc);

        await _devices.AddAsync(device, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return device.ToDto();
    }

    public async Task<DeviceAssetDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(id, cancellationToken);
        return device?.ToDto();
    }

    public async Task<IReadOnlyList<DeviceAssetDto>> ListAsync(DeviceStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var devices = status is null
            ? await _devices.ListAsync(cancellationToken)
            : await _devices.ListByStatusAsync(status.Value, cancellationToken);

        return devices.Select(d => d.ToDto()).ToList();
    }

    public async Task<DeviceAssetDto> ChangeStatusAsync(Guid id, DeviceStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(id, cancellationToken)
                     ?? throw new NotFoundException(nameof(DeviceAsset), id);

        device.ChangeStatus(newStatus); // the domain enforces the lifecycle
        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return device.ToDto();
    }
}