using IoTPlatform.Api.Contracts;
using IoTPlatform.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
public sealed class AlertRulesController(IAlertRuleService alertRuleService) : ControllerBase
{
    [HttpGet("api/devices/{id:guid}/alert-rules")]
    public async Task<IActionResult> GetForDevice(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await alertRuleService.GetForDeviceAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("api/devices/{id:guid}/alert-rules")]
    public async Task<IActionResult> Add(
        Guid id,
        [FromBody] AddAlertRuleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await alertRuleService.AddAsync(
            id,
            request.Name,
            request.MetricType,
            request.Operator,
            request.Threshold,
            request.Severity,
            cancellationToken);

        return Created($"/api/devices/{id}/alert-rules", result);
    }

    [HttpPost("api/alert-rules/{id:guid}/enable")]
    public async Task<IActionResult> Enable(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await alertRuleService.EnableAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("api/alert-rules/{id:guid}/disable")]
    public async Task<IActionResult> Disable(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await alertRuleService.DisableAsync(id, cancellationToken);
        return Ok(result);
    }
}
