using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.IntegrationTests;

/// <summary>
/// CONTRACT §3: times are UTC, ISO 8601 with "Z". Dates read back from the database must keep the "Z",
/// not only the ones a POST returns straight from the domain.
/// </summary>
[TestClass]
public sealed class UtcDateSerializationTests
{
    private static void AssertEndsWithZ(JsonElement item, string property)
    {
        var text = item.GetProperty(property).GetString();
        Assert.IsNotNull(text);
        Assert.EndsWith("Z", text, $"{property} should end with Z.");
    }

    [TestMethod]
    public async Task GetDevices_DatesReadFromDatabase_EndWithZ()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/devices");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var devices = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsGreaterThan(0, devices.GetArrayLength());
        foreach (var device in devices.EnumerateArray())
        {
            AssertEndsWithZ(device, "installedOnUtc");
            AssertEndsWithZ(device, "createdAtUtc");
        }
    }

    [TestMethod]
    public async Task GetMaintenance_DatesReadFromDatabase_EndWithZ()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        Guid deviceId;
        using (var scope = factory.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();
            var devices = await database.DeviceAssets.ToListAsync();
            deviceId = devices.Single(device => device.SerialNumber.Value == "IOT-0002-PU").Id;
        }

        var response = await client.GetAsync($"/api/devices/{deviceId}/maintenance");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var logs = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsGreaterThan(0, logs.GetArrayLength());
        foreach (var log in logs.EnumerateArray())
        {
            AssertEndsWithZ(log, "performedOnUtc");
        }
    }
}
