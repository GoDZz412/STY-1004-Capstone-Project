using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Api.Contracts;

public sealed record AddAlertRuleRequest(
    string Name,
    MetricType MetricType,
    ComparisonOperator Operator,
    decimal Threshold,
    AlertSeverity Severity);
