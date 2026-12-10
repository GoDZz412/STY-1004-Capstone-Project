using Microsoft.EntityFrameworkCore;
using IoTPlatform.Application.Exceptions;
using IoTPlatform.Application.Services;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;
using IoTPlatform.Domain.ValueObjects;
using IoTPlatform.Infrastructure.Repositories;
using IoTPlatform.UnitTests.TestHelpers;

namespace IoTPlatform.UnitTests.Application;

[TestClass]
public sealed class AlertRuleServiceTests
{
    private static DeviceAsset CreateDevice()
    {
        return new DeviceAsset(
            SerialNumber.Create("IOT-0001-PU"),
            "Pump 1",
            DeviceType.Pump,
            "Intake Station",
            new OperatingRange(0, 100, "bar"),
            DateTime.UtcNow.AddDays(-30));
    }

    private static AlertRuleService CreateService(SqliteTestDatabase db)
    {
        return new AlertRuleService(
            new DeviceAssetRepository(db.Context),
            new AlertRuleRepository(db.Context),
            db.Context);
    }

    [TestMethod]
    public async Task AddAsync_ValidRule_SavesAndReturnsRule()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();

        db.Context.Add(device);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.AddAsync(
            device.Id,
            "High pressure",
            MetricType.Pressure,
            ComparisonOperator.GreaterThan,
            9m,
            AlertSeverity.Critical);

        Assert.AreEqual(device.Id, result.DeviceAssetId);
        Assert.AreEqual("High pressure", result.Name);
        Assert.AreEqual("Pressure", result.MetricType);
        Assert.AreEqual("GreaterThan", result.Operator);
        Assert.AreEqual(9m, result.Threshold);
        Assert.AreEqual("Critical", result.Severity);
        Assert.IsTrue(result.IsEnabled);

        Assert.AreEqual(
            1,
            (await db.Context.AlertRules.ToListAsync()).Count);
    }

    [TestMethod]
    public async Task AddAsync_UnknownDevice_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();
        var service = CreateService(db);

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => service.AddAsync(
                Guid.NewGuid(),
                "High pressure",
                MetricType.Pressure,
                ComparisonOperator.GreaterThan,
                9m,
                AlertSeverity.Critical));

        Assert.AreEqual(0, (await db.Context.AlertRules.ToListAsync()).Count);
    }

    [TestMethod]
    public async Task GetForDeviceAsync_ExistingRules_ReturnsDeviceRules()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();

        device.AddAlertRule(
            "High pressure",
            MetricType.Pressure,
            ComparisonOperator.GreaterThan,
            9m,
            AlertSeverity.Critical);

        device.AddAlertRule(
            "Low pressure",
            MetricType.Pressure,
            ComparisonOperator.LessThan,
            2m,
            AlertSeverity.Warning);

        db.Context.Add(device);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var results = await service.GetForDeviceAsync(device.Id);

        Assert.HasCount(2, results);
        Assert.AreEqual("High pressure", results[0].Name);
        Assert.AreEqual("Low pressure", results[1].Name);
    }

    [TestMethod]
    public async Task GetForDeviceAsync_UnknownDevice_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();
        var service = CreateService(db);

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => service.GetForDeviceAsync(Guid.NewGuid()));
    }

    [TestMethod]
    public async Task EnableAsync_DisabledRule_EnablesAndSavesRule()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();

        var rule = device.AddAlertRule(
            "High pressure",
            MetricType.Pressure,
            ComparisonOperator.GreaterThan,
            9m,
            AlertSeverity.Critical);

        rule.Disable();

        db.Context.Add(device);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.EnableAsync(rule.Id);

        Assert.IsTrue(result.IsEnabled);

        var saved = await db.Context.AlertRules
            .SingleAsync(item => item.Id == rule.Id);

        Assert.IsTrue(saved.IsEnabled);
    }

    [TestMethod]
    public async Task EnableAsync_UnknownRule_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();
        var service = CreateService(db);

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => service.EnableAsync(Guid.NewGuid()));
    }

    [TestMethod]
    public async Task DisableAsync_EnabledRule_DisablesAndSavesRule()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();

        var rule = device.AddAlertRule(
            "High pressure",
            MetricType.Pressure,
            ComparisonOperator.GreaterThan,
            9m,
            AlertSeverity.Critical);

        db.Context.Add(device);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.DisableAsync(rule.Id);

        Assert.IsFalse(result.IsEnabled);

        var saved = await db.Context.AlertRules
            .SingleAsync(item => item.Id == rule.Id);

        Assert.IsFalse(saved.IsEnabled);
    }

    [TestMethod]
    public async Task DisableAsync_UnknownRule_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();
        var service = CreateService(db);

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => service.DisableAsync(Guid.NewGuid()));
    }
}
