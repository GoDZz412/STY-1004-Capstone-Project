using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.IntegrationTests;

[TestClass]
public sealed class DevicesEndpointsTests
{
    // Seed data: 8 devices. IOT-0002-PU exists, IOT-0008-PU is Decommissioned (see maintenance tests).
    private const int SeededDeviceCount = 8;
    private const string SeededDevice = "IOT-0002-PU";
    private const string DecommissionedDevice = "IOT-0008-PU";

    // Not in the seed data: used for registrations that must succeed.
    private const string NewSerial = "IOT-0099-PU";

    private const string DevicesRoute = "/api/devices";

    private static string DeviceRoute(Guid id) => $"{DevicesRoute}/{id}";

    private static string StatusRoute(Guid id) => $"{DevicesRoute}/{id}/status";

    private static async Task<Guid> GetDeviceIdAsync(CustomWebApplicationFactory factory, string serialNumber)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();

        var devices = await database.DeviceAssets.ToListAsync();
        return devices.Single(device => device.SerialNumber.Value == serialNumber).Id;
    }

    private static Dictionary<string, object> ValidBody(string serialNumber = NewSerial) => new()
    {
        ["serialNumber"] = serialNumber,
        ["name"] = "Integration Pump",
        ["deviceType"] = "Pump",
        ["location"] = "Plant A, Line 3",
        ["operatingMin"] = 1.5m,
        ["operatingMax"] = 8.0m,
        ["operatingUnit"] = "bar",
        ["installedOnUtc"] = DateTime.UtcNow.AddDays(-1),
    };

    private static async Task<Guid> RegisterNewDeviceAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(DevicesRoute, ValidBody());
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("id").GetGuid();
    }

    // ---------- GET /api/devices ----------

    [TestMethod]
    public async Task GetDevices_NoFilter_ReturnsAllSeededDevices()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(DevicesRoute);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var devices = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(SeededDeviceCount, devices.GetArrayLength());
    }

    [TestMethod]
    public async Task GetDevices_StatusFilter_ReturnsOnlyDevicesWithThatStatus()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"{DevicesRoute}?status=Decommissioned");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var devices = await response.Content.ReadFromJsonAsync<JsonElement>();
        var items = devices.EnumerateArray().ToList();
        Assert.IsNotEmpty(items);
        Assert.IsTrue(items.All(device => device.GetProperty("status").GetString() == "Decommissioned"));
        Assert.IsTrue(items.Any(device => device.GetProperty("serialNumber").GetString() == DecommissionedDevice));
    }

    [TestMethod]
    public async Task GetDevices_UnknownStatus_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"{DevicesRoute}?status=NotAStatus");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- GET /api/devices/{id} ----------

    [TestMethod]
    public async Task GetDevice_SeededDevice_ReturnsDevice()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, SeededDevice);

        var response = await client.GetAsync(DeviceRoute(deviceId));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var device = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(deviceId, device.GetProperty("id").GetGuid());
        Assert.AreEqual(SeededDevice, device.GetProperty("serialNumber").GetString());
    }

    [TestMethod]
    public async Task GetDevice_UnknownDevice_ReturnsNotFound()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(DeviceRoute(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- POST /api/devices ----------

    [TestMethod]
    public async Task PostDevice_ValidBody_ReturnsCreatedWithLocation()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(DevicesRoute, ValidBody());

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        Assert.AreEqual(DeviceRoute(id), response.Headers.Location?.ToString());
        Assert.AreEqual(NewSerial, created.GetProperty("serialNumber").GetString());
        Assert.AreEqual("Pump", created.GetProperty("deviceType").GetString());
        Assert.AreEqual("Provisioned", created.GetProperty("status").GetString());

        var fetched = await client.GetAsync(response.Headers.Location);
        Assert.AreEqual(HttpStatusCode.OK, fetched.StatusCode);

        var list = await client.GetFromJsonAsync<JsonElement>(DevicesRoute);
        Assert.AreEqual(SeededDeviceCount + 1, list.GetArrayLength());
    }

    [TestMethod]
    public async Task PostDevice_InvalidSerialNumber_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var body = ValidBody("not-a-serial");

        var response = await client.PostAsJsonAsync(DevicesRoute, body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(400, problem.GetProperty("status").GetInt32());
    }

    [TestMethod]
    public async Task PostDevice_OperatingMaxNotAboveMin_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var body = ValidBody();
        body["operatingMin"] = 10m;
        body["operatingMax"] = 5m;

        var response = await client.PostAsJsonAsync(DevicesRoute, body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task PostDevice_UnknownDeviceType_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var body = ValidBody();
        body["deviceType"] = "Toaster";

        var response = await client.PostAsJsonAsync(DevicesRoute, body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    [DataRow("serialNumber")]
    [DataRow("name")]
    [DataRow("deviceType")]
    [DataRow("operatingMin")]
    [DataRow("installedOnUtc")]
    public async Task PostDevice_MissingRequiredField_ReturnsBadRequest_AndSavesNothing(string field)
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var body = ValidBody();
        body.Remove(field);

        var response = await client.PostAsJsonAsync(DevicesRoute, body);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var list = await client.GetFromJsonAsync<JsonElement>(DevicesRoute);
        Assert.AreEqual(SeededDeviceCount, list.GetArrayLength());
    }

    [TestMethod]
    public async Task PostDevice_DuplicateSerialNumber_ReturnsConflict()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(DevicesRoute, ValidBody(SeededDevice));

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(409, problem.GetProperty("status").GetInt32());
    }

    // ---------- POST /api/devices/{id}/status ----------

    [TestMethod]
    public async Task PostStatus_AllowedTransition_ReturnsUpdatedDevice()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await RegisterNewDeviceAsync(client);

        var response = await client.PostAsJsonAsync(StatusRoute(deviceId), new { status = "Active" });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var device = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Active", device.GetProperty("status").GetString());

        var fetched = await client.GetFromJsonAsync<JsonElement>(DeviceRoute(deviceId));
        Assert.AreEqual("Active", fetched.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task PostStatus_ForbiddenTransition_ReturnsConflict()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, DecommissionedDevice);

        var response = await client.PostAsJsonAsync(StatusRoute(deviceId), new { status = "Active" });

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var device = await client.GetFromJsonAsync<JsonElement>(DeviceRoute(deviceId));
        Assert.AreEqual("Decommissioned", device.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task PostStatus_UnknownStatus_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, SeededDevice);

        var response = await client.PostAsJsonAsync(StatusRoute(deviceId), new { status = "Exploded" });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task PostStatus_MissingStatus_ReturnsBadRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();
        var deviceId = await GetDeviceIdAsync(factory, SeededDevice);

        var response = await client.PostAsJsonAsync(StatusRoute(deviceId), new Dictionary<string, object>());

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task PostStatus_UnknownDevice_ReturnsNotFound()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(StatusRoute(Guid.NewGuid()), new { status = "Active" });

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }
}