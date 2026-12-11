using IoTPlatform.Application.Exceptions;
using IoTPlatform.Application.Services;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;
using IoTPlatform.Domain.Exceptions;
using IoTPlatform.Domain.ValueObjects;
using IoTPlatform.UnitTests.TestHelpers;

namespace IoTPlatform.UnitTests.Application;

[TestClass]
public class DeviceAssetServiceTests
{
    private const string SerialA = "IOT-0001-PU";
    private const string SerialB = "IOT-0002-PU";
    private const string DeviceName = "Pump 1";
    private const string DeviceLocation = "Hall A";
    private const string RangeUnit = "Celsius";
    private const decimal RangeMin = 5m;
    private const decimal RangeMax = 80m;

    private FakeDeviceAssetRepository _repository = null!;
    private FakeUnitOfWork _unitOfWork = null!;
    private DeviceAssetService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _repository = new FakeDeviceAssetRepository();
        _unitOfWork = new FakeUnitOfWork();
        _service = new DeviceAssetService(_repository, _unitOfWork);
    }

    private static DeviceAsset CreateDevice(string serial) =>
        new(SerialNumber.Create(serial), DeviceName, DeviceType.Pump, DeviceLocation,
            new OperatingRange(RangeMin, RangeMax, RangeUnit), DateTime.UtcNow.AddDays(-1));

    private Task<IoTPlatform.Application.DTOs.DeviceAssetDto> Register(string serial = SerialA) =>
        _service.RegisterAsync(serial, DeviceName, DeviceType.Pump, DeviceLocation,
            RangeMin, RangeMax, RangeUnit, DateTime.UtcNow.AddDays(-1));

    // ---- RegisterAsync ----

    [TestMethod]
    public async Task RegisterAsync_ValidInput_ReturnsProvisionedDto()
    {
        var dto = await Register();

        Assert.AreNotEqual(Guid.Empty, dto.Id);
        Assert.AreEqual(SerialA, dto.SerialNumber);
        Assert.AreEqual(DeviceName, dto.Name);
        Assert.AreEqual(nameof(DeviceType.Pump), dto.DeviceType);
        Assert.AreEqual(DeviceLocation, dto.Location);
        Assert.AreEqual(nameof(DeviceStatus.Provisioned), dto.Status);
        Assert.AreEqual(RangeMin, dto.OperatingMin);
        Assert.AreEqual(RangeMax, dto.OperatingMax);
        Assert.AreEqual(RangeUnit, dto.OperatingUnit);
    }

    [TestMethod]
    public async Task RegisterAsync_ValidInput_AddsDeviceAndSavesOnce()
    {
        await Register();

        Assert.HasCount(1, _repository.Devices);
        Assert.AreEqual(1, _unitOfWork.SaveCount);
    }

    [TestMethod]
    public async Task RegisterAsync_DuplicateSerial_ThrowsConflictAndDoesNotSave()
    {
        _repository.Seed(CreateDevice(SerialA));

        await Assert.ThrowsExactlyAsync<ConflictException>(() => Register(SerialA));

        Assert.HasCount(1, _repository.Devices);
        Assert.AreEqual(0, _unitOfWork.SaveCount);
    }

    [TestMethod]
    public async Task RegisterAsync_DuplicateSerialWithDifferentCasing_ThrowsConflict()
    {
        _repository.Seed(CreateDevice(SerialA));

        await Assert.ThrowsExactlyAsync<ConflictException>(() => Register(SerialA.ToLowerInvariant()));
    }

    [TestMethod]
    public async Task RegisterAsync_InvalidSerial_ThrowsDomainExceptionAndDoesNotSave()
    {
        await Assert.ThrowsExactlyAsync<InvalidSerialNumberException>(() => Register("not-a-serial"));

        Assert.IsEmpty(_repository.Devices);
        Assert.AreEqual(0, _unitOfWork.SaveCount);
    }

    [TestMethod]
    public async Task RegisterAsync_InvalidRange_ThrowsDomainExceptionAndDoesNotSave()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperatingRangeException>(() =>
            _service.RegisterAsync(SerialA, DeviceName, DeviceType.Pump, DeviceLocation,
                RangeMax, RangeMin, RangeUnit, DateTime.UtcNow.AddDays(-1)));

        Assert.IsEmpty(_repository.Devices);
        Assert.AreEqual(0, _unitOfWork.SaveCount);
    }

    // ---- GetByIdAsync ----

    [TestMethod]
    public async Task GetByIdAsync_ExistingDevice_ReturnsDto()
    {
        var device = CreateDevice(SerialA);
        _repository.Seed(device);

        var dto = await _service.GetByIdAsync(device.Id);

        Assert.IsNotNull(dto);
        Assert.AreEqual(device.Id, dto.Id);
        Assert.AreEqual(SerialA, dto.SerialNumber);
    }

    [TestMethod]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var dto = await _service.GetByIdAsync(Guid.NewGuid());

        Assert.IsNull(dto);
    }

    // ---- ListAsync ----

    [TestMethod]
    public async Task ListAsync_NoStatus_ReturnsAllDevices()
    {
        _repository.Seed(CreateDevice(SerialA));
        _repository.Seed(CreateDevice(SerialB));

        var result = await _service.ListAsync();

        Assert.HasCount(2, result);
    }

    [TestMethod]
    public async Task ListAsync_WithStatus_ReturnsOnlyMatchingDevices()
    {
        var active = CreateDevice(SerialA);
        active.Activate();
        _repository.Seed(active);
        _repository.Seed(CreateDevice(SerialB)); // stays Provisioned

        var result = await _service.ListAsync(DeviceStatus.Active);

        Assert.HasCount(1, result);
        Assert.AreEqual(SerialA, result[0].SerialNumber);
        Assert.AreEqual(nameof(DeviceStatus.Active), result[0].Status);
    }

    [TestMethod]
    public async Task ListAsync_NoMatchingDevices_ReturnsEmptyList()
    {
        _repository.Seed(CreateDevice(SerialA));

        var result = await _service.ListAsync(DeviceStatus.Decommissioned);

        Assert.IsEmpty(result);
    }

    // ---- ChangeStatusAsync ----

    [TestMethod]
    public async Task ChangeStatusAsync_ValidTransition_UpdatesStatusAndSaves()
    {
        var device = CreateDevice(SerialA);
        _repository.Seed(device);

        var dto = await _service.ChangeStatusAsync(device.Id, DeviceStatus.Active);

        Assert.AreEqual(nameof(DeviceStatus.Active), dto.Status);
        Assert.AreEqual(DeviceStatus.Active, device.Status);
        Assert.AreEqual(1, _repository.UpdateCount);
        Assert.AreEqual(1, _unitOfWork.SaveCount);
    }

    [TestMethod]
    public async Task ChangeStatusAsync_UnknownId_ThrowsNotFoundAndDoesNotSave()
    {
        await Assert.ThrowsExactlyAsync<NotFoundException>(() =>
            _service.ChangeStatusAsync(Guid.NewGuid(), DeviceStatus.Active));

        Assert.AreEqual(0, _unitOfWork.SaveCount);
    }

    [TestMethod]
    public async Task ChangeStatusAsync_InvalidTransition_ThrowsDomainExceptionAndDoesNotSave()
    {
        var device = CreateDevice(SerialA); // Provisioned -> UnderMaintenance is not allowed
        _repository.Seed(device);

        await Assert.ThrowsExactlyAsync<InvalidStatusTransitionException>(() =>
            _service.ChangeStatusAsync(device.Id, DeviceStatus.UnderMaintenance));

        Assert.AreEqual(DeviceStatus.Provisioned, device.Status);
        Assert.AreEqual(0, _unitOfWork.SaveCount);
    }

    [TestMethod]
    public async Task ChangeStatusAsync_FromDecommissioned_ThrowsDomainException()
    {
        var device = CreateDevice(SerialA);
        device.Decommission();
        _repository.Seed(device);

        await Assert.ThrowsExactlyAsync<InvalidStatusTransitionException>(() =>
            _service.ChangeStatusAsync(device.Id, DeviceStatus.Active));

        Assert.AreEqual(0, _unitOfWork.SaveCount);
    }
}