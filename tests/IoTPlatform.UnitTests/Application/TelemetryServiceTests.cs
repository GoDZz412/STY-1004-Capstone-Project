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
public sealed class TelemetryServiceTests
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

    private static TelemetryService CreateService(SqliteTestDatabase db)
    {
        return new TelemetryService(
            new DeviceAssetRepository(db.Context),
            new TelemetryMetricRepository(db.Context),
            new AlertRuleRepository(db.Context),
            db.Context);
    }

    [TestMethod]
    public async Task RecordAsync_ValidReading_SavesReadingAndReturnsTriggeredRules()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();

        var triggeredRule = device.AddAlertRule(
            "High pressure",
            MetricType.Pressure,
            ComparisonOperator.GreaterThan,
            9m,
            AlertSeverity.Critical);

        device.AddAlertRule(
            "Very high pressure",
            MetricType.Pressure,
            ComparisonOperator.GreaterThan,
            50m,
            AlertSeverity.Warning);

        var disabledRule = device.AddAlertRule(
            "Disabled rule",
            MetricType.Pressure,
            ComparisonOperator.LessThan,
            2m,
            AlertSeverity.Warning);

        disabledRule.Disable();

        db.Context.Add(device);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.RecordAsync(
            device.Id,
            MetricType.Pressure,
            10m,
            "bar",
            DateTime.UtcNow);

        Assert.AreEqual(device.Id, result.Reading.DeviceAssetId);
        Assert.AreEqual("Pressure", result.Reading.MetricType);
        Assert.AreEqual(10m, result.Reading.Value);

        Assert.HasCount(1, result.TriggeredRules);
        Assert.AreEqual(triggeredRule.Id, result.TriggeredRules[0].Id);

        var saved = await db.Context.TelemetryMetrics
            .SingleAsync(metric => metric.Id == result.Reading.Id);

        Assert.AreEqual(10m, saved.Value);
    }

    [TestMethod]
    public async Task RecordAsync_UnknownDevice_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();
        var service = CreateService(db);

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => service.RecordAsync(
                Guid.NewGuid(),
                MetricType.Pressure,
                10m,
                "bar",
                DateTime.UtcNow));

        Assert.AreEqual(0, (await db.Context.TelemetryMetrics.ToListAsync()).Count);
    }

    [TestMethod]
    public async Task GetForDeviceAsync_ExistingReadings_ReturnsReadingsInTimeWindow()
    {
        using var db = SqliteTestDatabase.Create();
        var device = CreateDevice();

        db.Context.Add(device);
        await db.Context.SaveChangesAsync();

        var now = DateTime.UtcNow;

        var insideReading = new TelemetryMetric(
            device.Id,
            MetricType.Pressure,
            10m,
            "bar",
            now.AddMinutes(-30));

        var outsideReading = new TelemetryMetric(
            device.Id,
            MetricType.Pressure,
            20m,
            "bar",
            now.AddHours(-3));

        db.Context.AddRange(insideReading, outsideReading);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var results = await service.GetForDeviceAsync(
            device.Id,
            now.AddHours(-1),
            now);

        Assert.HasCount(1, results);
        Assert.AreEqual(insideReading.Id, results[0].Id);
    }

    [TestMethod]
    public async Task GetForDeviceAsync_UnknownDevice_ThrowsNotFoundException()
    {
        using var db = SqliteTestDatabase.Create();
        var service = CreateService(db);

        await Assert.ThrowsExactlyAsync<NotFoundException>(
            () => service.GetForDeviceAsync(
                Guid.NewGuid(),
                DateTime.UtcNow.AddHours(-1),
                DateTime.UtcNow));
    }
}
