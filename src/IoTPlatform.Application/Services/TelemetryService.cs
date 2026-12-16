using IoTPlatform.Application.Abstractions.Repositories;
using IoTPlatform.Application.DTOs;
using IoTPlatform.Application.Exceptions;
using IoTPlatform.Domain.Entities;
using IoTPlatform.Domain.Exceptions;

namespace IoTPlatform.Application.Services;

/// <summary>
/// Records telemetry and evaluates the device's enabled alert rules.
/// </summary>
public sealed class TelemetryService : ITelemetryService
{
    private readonly IDeviceAssetRepository _devices;
    private readonly ITelemetryMetricRepository _metrics;
    private readonly IAlertRuleRepository _alertRules;
    private readonly IUnitOfWork _unitOfWork;

    public TelemetryService(
        IDeviceAssetRepository devices,
        ITelemetryMetricRepository metrics,
        IAlertRuleRepository alertRules,
        IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(alertRules);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _devices = devices;
        _metrics = metrics;
        _alertRules = alertRules;
        _unitOfWork = unitOfWork;
    }

    public async Task<TelemetryRecordResultDto> RecordAsync(
        Guid deviceAssetId,
        IoTPlatform.Domain.Enums.MetricType metricType,
        decimal value,
        string unit,
        DateTime recordedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(deviceAssetId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeviceAsset), deviceAssetId);

        device.EnsureCanRecordTelemetry();

        if (device.Status == IoTPlatform.Domain.Enums.DeviceStatus.Decommissioned)
        {
            throw new DeviceDecommissionedException(device.Id);
        }

        var reading = new TelemetryMetric(
            deviceAssetId,
            metricType,
            value,
            unit,
            recordedAtUtc);

        await _metrics.AddAsync(reading, cancellationToken);

        var enabledRules = await _alertRules.GetEnabledForMetricAsync(
            deviceAssetId,
            metricType,
            cancellationToken);

        var triggeredRules = enabledRules
            .Where(rule => rule.IsTriggeredBy(reading))
            .Select(rule => rule.ToDto())
            .ToList();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new TelemetryRecordResultDto(
            reading.ToDto(),
            triggeredRules);
    }

    public async Task<IReadOnlyList<TelemetryMetricDto>> GetForDeviceAsync(
        Guid deviceAssetId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        if (fromUtc > toUtc)
        {
            throw new DomainValidationException(
                "The from date must be earlier than or equal to the to date.");
        }
        var device = await _devices.GetByIdAsync(deviceAssetId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeviceAsset), deviceAssetId);
        var readings = await _metrics.GetForDeviceAsync(
            deviceAssetId,
            fromUtc,
            toUtc,
            cancellationToken);

        return readings.Select(reading => reading.ToDto()).ToList();
    }
}

