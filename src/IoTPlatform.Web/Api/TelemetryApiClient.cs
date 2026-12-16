namespace IoTPlatform.Web.Api;

public sealed record RecordTelemetryRequest(
    string MetricType,
    decimal Value,
    string Unit,
    DateTime RecordedAtUtc);

public sealed record TelemetryMetricDto(
    Guid Id,
    Guid DeviceAssetId,
    string MetricType,
    decimal Value,
    string Unit,
    DateTime RecordedAtUtc);

public sealed record AlertRuleDto(
    Guid Id,
    Guid DeviceAssetId,
    string Name,
    string MetricType,
    string Operator,
    decimal Threshold,
    string Severity,
    bool IsEnabled);

public sealed record TelemetryRecordResultDto(
    TelemetryMetricDto Reading,
    IReadOnlyList<AlertRuleDto> TriggeredRules);

public sealed class TelemetryApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<IReadOnlyList<TelemetryMetricDto>> GetForDeviceAsync(
        Guid deviceId,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();

        if (from.HasValue)
            query.Add($"from={Uri.EscapeDataString(from.Value.ToUniversalTime().ToString("O"))}");

        if (to.HasValue)
            query.Add($"to={Uri.EscapeDataString(to.Value.ToUniversalTime().ToString("O"))}");

        var url = $"api/devices/{deviceId}/telemetry";

        if (query.Count > 0)
            url += "?" + string.Join("&", query);

        return GetAsync<IReadOnlyList<TelemetryMetricDto>>(url, cancellationToken);
    }

    public Task<TelemetryRecordResultDto> RecordAsync(
        Guid deviceId,
        RecordTelemetryRequest request,
        CancellationToken cancellationToken = default)
        => PostAsync<RecordTelemetryRequest, TelemetryRecordResultDto>(
            $"api/devices/{deviceId}/telemetry",
            request,
            cancellationToken);
}
