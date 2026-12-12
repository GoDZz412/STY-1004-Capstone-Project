using IoTPlatform.Application.DTOs;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Application.Services;

public interface IAlertRuleService
{
    Task<AlertRuleDto> AddAsync(
        Guid deviceAssetId,
        string name,
        MetricType metricType,
        ComparisonOperator @operator,
        decimal threshold,
        AlertSeverity severity,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlertRuleDto>> GetForDeviceAsync(
        Guid deviceAssetId,
        CancellationToken cancellationToken = default);

    Task<AlertRuleDto> EnableAsync(
        Guid ruleId,
        CancellationToken cancellationToken = default);

    Task<AlertRuleDto> DisableAsync(
        Guid ruleId,
        CancellationToken cancellationToken = default);
}
