using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.IntegrationTests;

[TestClass]
public sealed class TelemetryEndpointsTests
{
    private static async Task<Guid> GetDeviceIdAsync(
        CustomWebApplicationFactory factory,
        string serialNumber)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();

        var devices = await database.DeviceAssets.ToListAsync();
        var device = devices.Single(device => device.SerialNumber.Value == serialNumber);

        return device.Id;
    }

    [TestMethod]
    public async Task PostTelemetry_ReturnsCreated_AndPersistsTriggeredAlert()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0001-PU");
        int initialCount;
        using (var initialScope = factory.Services.CreateScope())
        {
            var initialDatabase = initialScope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();
            initialCount = await initialDatabase.TelemetryMetrics.CountAsync(metric => metric.DeviceAssetId == deviceId);
        }

        var request = new
        {
            metricType = "Pressure",
            value = 10.5m,
            unit = "bar",
            recordedAtUtc = DateTime.UtcNow
        };

        var response = await client.PostAsJsonAsync(
            $"/api/devices/{deviceId}/telemetry",
            request);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        Assert.AreEqual(
            $"/api/devices/{deviceId}/telemetry",
            response.Headers.Location?.ToString());

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.AreEqual("Pressure", body.GetProperty("reading").GetProperty("metricType").GetString());
        Assert.AreEqual(10.5m, body.GetProperty("reading").GetProperty("value").GetDecimal());

        var triggeredRules = body.GetProperty("triggeredRules");
        Assert.AreEqual(1, triggeredRules.GetArrayLength());
        Assert.AreEqual(
            "Intake pump high pressure",
            triggeredRules[0].GetProperty("name").GetString());

        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();

        Assert.AreEqual(initialCount + 1, await database.TelemetryMetrics.CountAsync(metric => metric.DeviceAssetId == deviceId));
    }

    [TestMethod]
    public async Task PostTelemetry_ForDecommissionedDevice_ReturnsConflict_AndDoesNotPersist()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0008-PU");

        int initialCount;
        using (var scope = factory.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();
            initialCount = await database.TelemetryMetrics.CountAsync(
                metric => metric.DeviceAssetId == deviceId);
        }

        var request = new
        {
            metricType = "Pressure",
            value = 5.0m,
            unit = "bar",
            recordedAtUtc = DateTime.UtcNow
        };

        var response = await client.PostAsJsonAsync(
            $"/api/devices/{deviceId}/telemetry",
            request);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);

        using var verifyScope = factory.Services.CreateScope();
        var verifyDatabase = verifyScope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();

        var finalCount = await verifyDatabase.TelemetryMetrics.CountAsync(
            metric => metric.DeviceAssetId == deviceId);

        Assert.AreEqual(initialCount, finalCount);
    }
}
