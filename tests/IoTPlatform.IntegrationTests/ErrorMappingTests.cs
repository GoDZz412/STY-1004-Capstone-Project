using IoTPlatform.Api.Errors;
using IoTPlatform.Application.Exceptions;
using IoTPlatform.Domain.Enums;
using IoTPlatform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace IoTPlatform.IntegrationTests;

/// <summary>
/// The exception → status code table from CONTRACT.md §4 (B01). Calls <see cref="ApiExceptionHandler.Map"/> directly,
/// so it needs no test server.
/// </summary>
[TestClass]
public sealed class ErrorMappingTests
{
    [TestMethod]
    public void Map_DomainValidationException_Returns400WithMessage()
    {
        var ex = new DomainValidationException("Name is required.");

        var (status, _, detail) = ApiExceptionHandler.Map(ex);

        Assert.AreEqual(400, status);
        Assert.AreEqual(ex.Message, detail);
    }

    [TestMethod]
    public void Map_InvalidSerialNumberException_Returns400() =>
        Assert.AreEqual(400, ApiExceptionHandler.Map(new InvalidSerialNumberException("bad")).Status);

    [TestMethod]
    public void Map_InvalidOperatingRangeException_Returns400() =>
        Assert.AreEqual(400, ApiExceptionHandler.Map(new InvalidOperatingRangeException("Max must be greater than Min.")).Status);

    [TestMethod]
    public void Map_NotFoundException_Returns404WithMessage()
    {
        var ex = new NotFoundException("DeviceAsset", Guid.NewGuid());

        var (status, _, detail) = ApiExceptionHandler.Map(ex);

        Assert.AreEqual(404, status);
        Assert.AreEqual(ex.Message, detail);
    }

    [TestMethod]
    public void Map_InvalidStatusTransitionException_Returns409() =>
        Assert.AreEqual(409, ApiExceptionHandler.Map(
            new InvalidStatusTransitionException(DeviceStatus.Active, DeviceStatus.Provisioned)).Status);

    [TestMethod]
    public void Map_DeviceDecommissionedException_Returns409() =>
        Assert.AreEqual(409, ApiExceptionHandler.Map(new DeviceDecommissionedException(Guid.NewGuid())).Status);

    [TestMethod]
    public void Map_ConflictException_Returns409() =>
        Assert.AreEqual(409, ApiExceptionHandler.Map(new ConflictException("Serial number already registered.")).Status);

    [TestMethod]
    [DataRow("Cannot insert duplicate key row in object 'dbo.DeviceAssets' with unique index 'IX_DeviceAssets_SerialNumber'.")] // SQL Server
    [DataRow("SQLite Error 19: 'UNIQUE constraint failed: DeviceAssets.SerialNumber'.")]                                      // SQLite
    public void Map_DuplicateSerialDbUpdateException_Returns409(string databaseMessage)
    {
        var ex = new DbUpdateException("An error occurred while saving the entity changes.", new Exception(databaseMessage));

        var (status, _, detail) = ApiExceptionHandler.Map(ex);

        Assert.AreEqual(409, status);
        Assert.IsNotNull(detail);
        Assert.DoesNotContain("dbo", detail); // no database internals in the body
    }

    [TestMethod]
    public void Map_OtherDbUpdateException_Returns500()
    {
        var ex = new DbUpdateException("save failed", new Exception("The INSERT statement conflicted with the FOREIGN KEY constraint."));

        Assert.AreEqual(500, ApiExceptionHandler.Map(ex).Status);
    }

    [TestMethod]
    public void Map_UnknownException_Returns500WithoutDetail()
    {
        var ex = new InvalidOperationException("secret internal state");

        var (status, title, detail) = ApiExceptionHandler.Map(ex);

        Assert.AreEqual(500, status);
        Assert.IsNull(detail);
        Assert.DoesNotContain("secret", title);
    }
}
