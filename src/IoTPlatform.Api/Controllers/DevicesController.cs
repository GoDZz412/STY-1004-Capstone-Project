using IoTPlatform.Api.Contracts;
using IoTPlatform.Application.Services;
using IoTPlatform.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Device registry. Thin: one service call per action; errors are mapped by <c>ApiExceptionHandler</c>
/// (404 unknown device, 400 invalid input, 409 duplicate serial or forbidden status transition).
/// </summary>
[ApiController]
[Route("api/devices")]
public sealed class DevicesController(IDeviceAssetService deviceService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] DeviceStatus? status, CancellationToken cancellationToken)
    {
        // An unknown ?status= value fails model binding, and [ApiController] answers 400 before this runs.
        var devices = await deviceService.ListAsync(status, cancellationToken);
        return Ok(devices);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var device = await deviceService.GetByIdAsync(id, cancellationToken);
        return device is null ? NotFound() : Ok(device);
    }

    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDeviceRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] on the request guarantees these values here ([ApiController] returns 400 otherwise).
        var device = await deviceService.RegisterAsync(
            request.SerialNumber,
            request.Name,
            request.DeviceType!.Value,
            request.Location,
            request.OperatingMin!.Value,
            request.OperatingMax!.Value,
            request.OperatingUnit,
            request.InstalledOnUtc!.Value,
            cancellationToken);

        return Created($"/api/devices/{device.Id}", device);
    }

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeStatusRequest request,
        CancellationToken cancellationToken)
    {
        var device = await deviceService.ChangeStatusAsync(id, request.Status!.Value, cancellationToken);
        return Ok(device);
    }
}