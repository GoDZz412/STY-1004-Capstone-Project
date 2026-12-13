using IoTPlatform.Api.Contracts;
using IoTPlatform.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Maintenance history of a device. Thin: one service call per action; errors are mapped by
/// <c>ApiExceptionHandler</c> (404 unknown device, 400 invalid input, 409 decommissioned device).
/// </summary>
[ApiController]
[Route("api/devices/{id:guid}/maintenance")]
public sealed class MaintenanceController(IMaintenanceService maintenanceService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetForDevice(Guid id, CancellationToken cancellationToken)
    {
        var logs = await maintenanceService.GetForDeviceAsync(id, cancellationToken);
        return Ok(logs);
    }

    [HttpPost]
    public async Task<IActionResult> Log(
        Guid id,
        [FromBody] LogMaintenanceRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] on the request guarantees both values here ([ApiController] returns 400 otherwise).
        var log = await maintenanceService.LogAsync(
            id,
            request.MaintenanceType!.Value,
            request.Technician,
            request.Description,
            request.PerformedOnUtc!.Value,
            cancellationToken);

        return Created($"/api/devices/{id}/maintenance", log);
    }
}
