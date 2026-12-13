using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.IntegrationTests;

[TestClass]
public sealed class AlertRuleEndpointsTests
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
    public async Task GetAlertRules_ReturnsOk_WithRules()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0001-PU");

        var response = await client.GetAsync(
            $"/api/devices/{deviceId}/alert-rules");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.IsGreaterThan(0, body.GetArrayLength());
        Assert.IsTrue(body.EnumerateArray().Any(rule =>
            rule.GetProperty("name").GetString() ==
            "Intake pump high pressure"));
    }

    [TestMethod]
    public async Task PostAlertRule_ReturnsCreated_WithLocation()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0001-PU");

        var request = new
        {
            name = "Integration test temperature rule",
            metricType = "Temperature",
            @operator = "GreaterThan",
            threshold = 80m,
            severity = "Warning"
        };

        var response = await client.PostAsJsonAsync(
            $"/api/devices/{deviceId}/alert-rules",
            request);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        Assert.AreEqual(
            $"/api/devices/{deviceId}/alert-rules",
            response.Headers.Location?.ToString());

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.AreEqual(
            "Integration test temperature rule",
            body.GetProperty("name").GetString());
        Assert.AreEqual(
            "Temperature",
            body.GetProperty("metricType").GetString());
    }

    [TestMethod]
    public async Task PostAlertRule_ReturnsConflict_ForDecommissionedDevice()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0008-PU");

        var request = new
        {
            name = "Test rule for decommissioned device",
            metricType = "Pressure",
            @operator = "GreaterThan",
            threshold = 5m,
            severity = "Warning"
        };

        var response = await client.PostAsJsonAsync(
            $"/api/devices/{deviceId}/alert-rules",
            request);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task GetAlertRules_ReturnsNotFound_ForUnknownDevice()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            $"/api/devices/{Guid.NewGuid()}/alert-rules");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task EnableAndDisableAlertRule_ReturnOk()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var deviceId = await GetDeviceIdAsync(factory, "IOT-0001-PU");

        var listResponse = await client.GetAsync(
            $"/api/devices/{deviceId}/alert-rules");

        Assert.AreEqual(HttpStatusCode.OK, listResponse.StatusCode);

        var rules = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        var rule = rules.EnumerateArray().First();
        var ruleId = rule.GetProperty("id").GetGuid();

        var disableResponse = await client.PostAsync(
            $"/api/alert-rules/{ruleId}/disable",
            content: null);

        Assert.AreEqual(HttpStatusCode.OK, disableResponse.StatusCode);

        var disabledBody =
            await disableResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.IsFalse(disabledBody.GetProperty("isEnabled").GetBoolean());

        var enableResponse = await client.PostAsync(
            $"/api/alert-rules/{ruleId}/enable",
            content: null);

        Assert.AreEqual(HttpStatusCode.OK, enableResponse.StatusCode);

        var enabledBody =
            await enableResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.IsTrue(enabledBody.GetProperty("isEnabled").GetBoolean());
    }

    [TestMethod]
    public async Task EnableAlertRule_ReturnsNotFound_ForUnknownRule()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/alert-rules/{Guid.NewGuid()}/enable",
            content: null);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task DisableAlertRule_ReturnsNotFound_ForUnknownRule()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/alert-rules/{Guid.NewGuid()}/disable",
            content: null);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }
}
