using IoTPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace IoTPlatform.IntegrationTests;

[TestClass]
public sealed class CustomWebApplicationFactoryTests
{
    [TestMethod]
    public void Factory_CreatesSqliteDatabase_AndSeedsEightDevices()
    {
        using var factory = new CustomWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var database = scope.ServiceProvider
            .GetRequiredService<IoTPlatformDbContext>();

        Assert.IsTrue(database.Database.IsSqlite());
        Assert.IsTrue(database.Database.CanConnect());
        Assert.AreEqual(8, database.DeviceAssets.Count());
    }

    [TestMethod]
    public async Task HealthEndpoint_ReturnsOk()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }
}
