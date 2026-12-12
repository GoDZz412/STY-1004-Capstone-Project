namespace IoTPlatform.Application.DTOs;

public sealed record TelemetryRecordResultDto(
    TelemetryMetricDto Reading,
    IReadOnlyList<AlertRuleDto> TriggeredRules);
