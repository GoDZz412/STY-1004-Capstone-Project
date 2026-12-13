using IoTPlatform.Api.Contracts;
using IoTPlatform.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
[Route("api/devices/{id:guid}/telemetry")]
public sealed class TelemetryController(ITelemetryService telemetryService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Record(
        Guid id,
        [FromBody] RecordTelemetryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await telemetryService.RecordAsync(
            id,
            request.MetricType,
            request.Value,
            request.Unit,
            request.RecordedAtUtc,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetForDevice(
        Guid id,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var toUtc = to ?? DateTime.UtcNow;
        var fromUtc = from ?? toUtc.AddHours(-24);

        var result = await telemetryService.GetForDeviceAsync(
            id,
            fromUtc,
            toUtc,
            cancellationToken);

        return Ok(result);
    }
}
