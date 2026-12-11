using IoTPlatform.Application.Abstractions.Repositories;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;
using IoTPlatform.Domain.ValueObjects;

namespace IoTPlatform.UnitTests.TestHelpers;

/// <summary>In-memory fake of IDeviceAssetRepository for service unit tests (no database).</summary>
public sealed class FakeDeviceAssetRepository : IDeviceAssetRepository
{
    private readonly List<DeviceAsset> _devices = new();

    public IReadOnlyList<DeviceAsset> Devices => _devices;
    public int UpdateCount { get; private set; }

    public void Seed(DeviceAsset device) => _devices.Add(device);

    public Task<DeviceAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_devices.FirstOrDefault(d => d.Id == id));

    public Task<DeviceAsset?> GetBySerialNumberAsync(SerialNumber serialNumber,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_devices.FirstOrDefault(d => d.SerialNumber == serialNumber));

    public Task<IReadOnlyList<DeviceAsset>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DeviceAsset>>(_devices.ToList());

    public Task<IReadOnlyList<DeviceAsset>> ListByStatusAsync(DeviceStatus status,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DeviceAsset>>(_devices.Where(d => d.Status == status).ToList());

    public Task<bool> ExistsBySerialNumberAsync(SerialNumber serialNumber,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_devices.Any(d => d.SerialNumber == serialNumber));

    public Task AddAsync(DeviceAsset device, CancellationToken cancellationToken = default)
    {
        _devices.Add(device);
        return Task.CompletedTask;
    }

    public void Update(DeviceAsset device) => UpdateCount++;

    public void Remove(DeviceAsset device) => _devices.Remove(device);
}