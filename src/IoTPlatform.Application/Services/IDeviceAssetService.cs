using IoTPlatform.Application.DTOs;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Application.Services;

public interface IDeviceAssetService
{
    Task<DeviceAssetDto> RegisterAsync(string serialNumber, string name, DeviceType deviceType, string location,
        decimal operatingMin, decimal operatingMax, string operatingUnit, DateTime installedOnUtc,
        CancellationToken cancellationToken = default);

    Task<DeviceAssetDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lists all devices, or only those with the given status when <paramref name="status"/> is set.</summary>
    Task<IReadOnlyList<DeviceAssetDto>> ListAsync(DeviceStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<DeviceAssetDto> ChangeStatusAsync(Guid id, DeviceStatus newStatus,
        CancellationToken cancellationToken = default);
}