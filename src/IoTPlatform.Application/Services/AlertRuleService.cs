using IoTPlatform.Application.Abstractions.Repositories;
using IoTPlatform.Application.DTOs;
using IoTPlatform.Application.Exceptions;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Application.Services;

/// <summary>
/// Manages alert rules through the device and alert rule domain entities.
/// </summary>
public sealed class AlertRuleService : IAlertRuleService
{
    private readonly IDeviceAssetRepository _devices;
    private readonly IAlertRuleRepository _alertRules;
    private readonly IUnitOfWork _unitOfWork;

    public AlertRuleService(
        IDeviceAssetRepository devices,
        IAlertRuleRepository alertRules,
        IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentNullException.ThrowIfNull(alertRules);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _devices = devices;
        _alertRules = alertRules;
        _unitOfWork = unitOfWork;
    }

    public async Task<AlertRuleDto> AddAsync(
        Guid deviceAssetId,
        string name,
        MetricType metricType,
        ComparisonOperator @operator,
        decimal threshold,
        AlertSeverity severity,
        CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(deviceAssetId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeviceAsset), deviceAssetId);

        var rule = device.AddAlertRule(
            name,
            metricType,
            @operator,
            threshold,
            severity);

        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return rule.ToDto();
    }

    public async Task<IReadOnlyList<AlertRuleDto>> GetForDeviceAsync(
        Guid deviceAssetId,
        CancellationToken cancellationToken = default)
    {
        _ = await _devices.GetByIdAsync(deviceAssetId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeviceAsset), deviceAssetId);

        var rules = await _alertRules.GetForDeviceAsync(
            deviceAssetId,
            cancellationToken);

        return rules.Select(rule => rule.ToDto()).ToList();
    }

    public async Task<AlertRuleDto> EnableAsync(
        Guid ruleId,
        CancellationToken cancellationToken = default)
    {
        var rule = await _alertRules.GetByIdAsync(ruleId, cancellationToken)
            ?? throw new NotFoundException(nameof(AlertRule), ruleId);

        rule.Enable();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return rule.ToDto();
    }

    public async Task<AlertRuleDto> DisableAsync(
        Guid ruleId,
        CancellationToken cancellationToken = default)
    {
        var rule = await _alertRules.GetByIdAsync(ruleId, cancellationToken)
            ?? throw new NotFoundException(nameof(AlertRule), ruleId);

        rule.Disable();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return rule.ToDto();
    }
}
