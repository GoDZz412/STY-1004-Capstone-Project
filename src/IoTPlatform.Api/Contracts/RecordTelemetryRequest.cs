using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Api.Contracts;

public sealed record RecordTelemetryRequest(
    MetricType MetricType,
    decimal Value,
    string Unit,
    DateTime RecordedAtUtc);
