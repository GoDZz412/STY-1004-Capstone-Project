namespace IoTPlatform.Web.Api;

public sealed record AddAlertRuleRequest(
    string Name,
    string MetricType,
    string Operator,
    decimal Threshold,
    string Severity);

public sealed class AlertRulesApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<IReadOnlyList<AlertRuleDto>> GetForDeviceAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
        => GetAsync<IReadOnlyList<AlertRuleDto>>(
            $"api/devices/{deviceId}/alert-rules",
            cancellationToken);

    public Task<AlertRuleDto> AddAsync(
        Guid deviceId,
        AddAlertRuleRequest request,
        CancellationToken cancellationToken = default)
        => PostAsync<AddAlertRuleRequest, AlertRuleDto>(
            $"api/devices/{deviceId}/alert-rules",
            request,
            cancellationToken);

    public async Task<AlertRuleDto> EnableAsync(
        Guid ruleId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            $"api/alert-rules/{ruleId}/enable",
            null,
            cancellationToken);

        return await response.Content.ReadFromJsonAsync<AlertRuleDto>(
            JsonOptions,
            cancellationToken)
            ?? throw new ApiException(ApiProblem.UnreadableResponse((int)response.StatusCode));
    }

    public async Task<AlertRuleDto> DisableAsync(
        Guid ruleId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            $"api/alert-rules/{ruleId}/disable",
            null,
            cancellationToken);

        return await response.Content.ReadFromJsonAsync<AlertRuleDto>(
            JsonOptions,
            cancellationToken)
            ?? throw new ApiException(ApiProblem.UnreadableResponse((int)response.StatusCode));
    }
}
