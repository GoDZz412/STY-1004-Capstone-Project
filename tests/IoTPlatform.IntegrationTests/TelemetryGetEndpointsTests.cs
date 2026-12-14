using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.IntegrationTests;

[TestClass]
public sealed class TelemetryGetEndpointsTests
{
    private static async Task<Guid> GetDeviceIdAsync(
        CustomWebApplicationFactory factory,
        string serialNumber)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();

        var devices = await database.DeviceAssets.ToListAsync();
        var device = devices.Single(
            device => device.SerialNumber.Value == serialNumber);

        return device.Id;
    }

    [TestMethod]
    public async Task GetTelemetry_ReturnsOk_WithReadings()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0001-PU");

        var response = await client.GetAsync(
    $"/api/devices/{deviceId}/telemetry?from=2026-10-28T00:00:00Z&to=2026-10-30T00:00:00Z");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.IsGreaterThan(0, body.GetArrayLength());
        Assert.IsTrue(body.EnumerateArray().Any(reading =>
            reading.GetProperty("deviceAssetId").GetGuid() == deviceId));
    }

    [TestMethod]
    public async Task GetTelemetry_ReturnsNotFound_ForUnknownDevice()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            $"/api/devices/{Guid.NewGuid()}/telemetry");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task GetTelemetry_ReturnsBadRequest_WhenFromIsAfterTo()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0001-PU");

        var from = Uri.EscapeDataString("2026-12-11T12:00:00Z");
        var to = Uri.EscapeDataString("2026-12-11T10:00:00Z");

        var response = await client.GetAsync(
            $"/api/devices/{deviceId}/telemetry?from={from}&to={to}");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.AreEqual(
            400,
            body.GetProperty("status").GetInt32());
    }
}
