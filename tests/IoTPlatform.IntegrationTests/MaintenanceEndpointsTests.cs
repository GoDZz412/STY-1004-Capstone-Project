using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.IntegrationTests;

[TestClass]
public sealed class MaintenanceEndpointsTests
{
    // Seed data (maintenance-logs.json): IOT-0002-PU has two logs, IOT-0008-PU is Decommissioned.
    private const string DeviceWithTwoLogs = "IOT-0002-PU";
    private const string DecommissionedDevice = "IOT-0008-PU";

    private static async Task<Guid> GetDeviceIdAsync(CustomWebApplicationFactory factory, string serialNumber)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();

        var devices = await database.DeviceAssets.ToListAsync();
        return devices.Single(device => device.SerialNumber.Value == serialNumber).Id;
    }

    private static Dictionary<string, object> ValidBody() => new()
    {
        ["maintenanceType"] = "Repair",
        ["technician"] = "Integration Tech",
        ["description"] = "Replaced the seal.",
        ["performedOnUtc"] = DateTime.UtcNow.AddHours(-1),
    };

    private static string Route(Guid deviceId) => $"/api/devices/{deviceId}/maintenance";

    [TestMethod]
    public async Task GetMaintenance_SeededDevice_ReturnsLogsNewestFirst()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);

        var response = await client.GetAsync(Route(deviceId));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var logs = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(2, logs.GetArrayLength());
        Assert.AreEqual(
            new DateTime(2026, 10, 31, 9, 0, 0, DateTimeKind.Utc),
            logs[0].GetProperty("performedOnUtc").GetDateTime());
        Assert.AreEqual(
            new DateTime(2026, 10, 29, 13, 30, 0, DateTimeKind.Utc),
            logs[1].GetProperty("performedOnUtc").GetDateTime());
    }

    [TestMethod]
    public async Task PostMaintenance_ValidBody_ReturnsCreatedWithLocation()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);

        var response = await client.PostAsJsonAsync(Route(deviceId), ValidBody());

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        Assert.AreEqual(Route(deviceId), response.Headers.Location?.ToString());
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Integration Tech", created.GetProperty("technician").GetString());
        Assert.AreEqual("Repair", created.GetProperty("maintenanceType").GetString());

        var list = await client.GetFromJsonAsync<JsonElement>(Route(deviceId));
        Assert.AreEqual(3, list.GetArrayLength());
        Assert.AreEqual(created.GetProperty("id").GetGuid(), list[0].GetProperty("id").GetGuid());
    }

    [TestMethod]
    public async Task PostMaintenance_BlankTechnician_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);
        var body = ValidBody();
        body["technician"] = "";

        var response = await client.PostAsJsonAsync(Route(deviceId), body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(400, problem.GetProperty("status").GetInt32());
    }

    [TestMethod]
    public async Task PostMaintenance_FutureDate_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);
        var body = ValidBody();
        body["performedOnUtc"] = DateTime.UtcNow.AddDays(1);

        var response = await client.PostAsJsonAsync(Route(deviceId), body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task PostMaintenance_DescriptionTooLong_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);
        var body = ValidBody();
        body["description"] = new string('x', 1001);

        var response = await client.PostAsJsonAsync(Route(deviceId), body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task PostMaintenance_UnknownMaintenanceType_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);
        var body = ValidBody();
        body["maintenanceType"] = "Cleaning";

        var response = await client.PostAsJsonAsync(Route(deviceId), body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    [DataRow("performedOnUtc")]
    [DataRow("maintenanceType")]
    public async Task PostMaintenance_MissingRequiredField_ReturnsBadRequest_AndSavesNothing(string field)
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DeviceWithTwoLogs);
        var body = ValidBody();
        body.Remove(field);

        var response = await client.PostAsJsonAsync(Route(deviceId), body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var list = await client.GetFromJsonAsync<JsonElement>(Route(deviceId));
        Assert.AreEqual(2, list.GetArrayLength());
    }

    [TestMethod]
    public async Task GetMaintenance_UnknownDevice_ReturnsNotFound()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(Route(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task PostMaintenance_UnknownDevice_ReturnsNotFound()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(Route(Guid.NewGuid()), ValidBody());

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task PostMaintenance_DecommissionedDevice_ReturnsConflict()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DecommissionedDevice);

        var response = await client.PostAsJsonAsync(Route(deviceId), ValidBody());

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }
}
