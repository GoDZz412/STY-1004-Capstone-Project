using IoTPlatform.Application.Exceptions;
using IoTPlatform.Application.Services;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;
using IoTPlatform.Domain.Exceptions;
using IoTPlatform.Domain.ValueObjects;
using IoTPlatform.Infrastructure.Repositories;
using IoTPlatform.UnitTests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace IoTPlatform.UnitTests.Application;

[TestClass]
public sealed class MaintenanceServiceTests
{
    private static DeviceAsset CreateDevice() =>
        new(
            SerialNumber.Create("IOT-0001-PU"),
            "Pump 1",
            DeviceType.Pump,
            "Intake Station",
            new OperatingRange(0, 100, "bar"),
            DateTime.UtcNow.AddDays(-30));

    private static MaintenanceService CreateService(SqliteTestDatabase db) =>
        new(
            new DeviceAssetRepository(db.Context),
            new MaintenanceLogRepository(db.Context),
            db.Context);

    private static async Task<DeviceAsset> SaveDeviceAsync(SqliteTestDatabase db, DeviceAsset device)
    {
        db.Context.Add(device);
        await db.Context.SaveChangesAsync();
        return device;
    }

    private static async Task<int> CountLogsInNewContextAsync(SqliteTestDatabase db)
    {
        using var context = db.CreateNewContext();
        return await context.MaintenanceLogs.CountAsync();
    }

    [TestMethod]
    public async Task LogAsync_ValidInput_SavesAndReturnsLog()
    {
        using var db = SqliteTestDatabase.Create();
        var device = await SaveDeviceAsync(db, CreateDevice());
        var performedOn = DateTime.UtcNow.AddHours(-2);

        var result = await CreateService(db).LogAsync(
            device.Id, MaintenanceType.Inspection, "Jane Tech", "Checked the seals.", performedOn);

        Assert.AreEqual(device.Id, result.DeviceAssetId);
        Assert.AreEqual("Inspection", result.MaintenanceType);
        Assert.AreEqual("Jane Tech", result.Technician);
        Assert.AreEqual("Checked the seals.", result.Description);
        Assert.AreEqual(performedOn, result.PerformedOnUtc);
        Assert.AreEqual(1, await CountLogsInNewContextAsync(db));
    }

    [TestMethod]
    public async Task LogAsync_UnknownDevice_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => CreateService(db).LogAsync(
                Guid.NewGuid(), MaintenanceType.Repair, "Jane Tech", "Fixed it.", DateTime.UtcNow.AddHours(-1)));
    }

    [TestMethod]
    public async Task LogAsync_DecommissionedDevice_ThrowsDeviceDecommissionedException_AndSavesNothing()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();
        device.Decommission();
        await SaveDeviceAsync(db, device);

        await Assert.ThrowsExactlyAsync<DeviceDecommissionedException>(
            () => CreateService(db).LogAsync(
                device.Id, MaintenanceType.Repair, "Jane Tech", "Fixed it.", DateTime.UtcNow.AddHours(-1)));

        Assert.AreEqual(0, await CountLogsInNewContextAsync(db));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task LogAsync_BlankTechnician_ThrowsDomainValidationException(string technician)
    {
        using var db = SqliteTestDatabase.Create();
        var device = await SaveDeviceAsync(db, CreateDevice());

        await Assert.ThrowsExactlyAsync<DomainValidationException>(
            () => CreateService(db).LogAsync(
                device.Id, MaintenanceType.Repair, technician, "Fixed it.", DateTime.UtcNow.AddHours(-1)));

        Assert.AreEqual(0, await CountLogsInNewContextAsync(db));
    }

    [TestMethod]
    public async Task GetForDeviceAsync_ReturnsLogsNewestFirst()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();
        device.LogMaintenance(MaintenanceType.Inspection, "Jane Tech", "Older visit.", DateTime.UtcNow.AddDays(-5));
        device.LogMaintenance(MaintenanceType.Repair, "Jane Tech", "Newer visit.", DateTime.UtcNow.AddDays(-1));
        await SaveDeviceAsync(db, device);

        var results = await CreateService(db).GetForDeviceAsync(device.Id);

        Assert.HasCount(2, results);
        Assert.AreEqual("Newer visit.", results[0].Description);
        Assert.AreEqual("Older visit.", results[1].Description);
    }

    [TestMethod]
    public async Task GetForDeviceAsync_DeviceWithoutLogs_ReturnsEmptyList()
    {
        using var db = SqliteTestDatabase.Create();
        var device = await SaveDeviceAsync(db, CreateDevice());

        var results = await CreateService(db).GetForDeviceAsync(device.Id);

        Assert.IsEmpty(results);
    }

    [TestMethod]
    public async Task GetForDeviceAsync_UnknownDevice_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => CreateService(db).GetForDeviceAsync(Guid.NewGuid()));
    }
}
