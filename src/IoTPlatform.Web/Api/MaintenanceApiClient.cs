namespace IoTPlatform.Web.Api;

/// <summary>Calls the maintenance endpoints (CONTRACT §3, B03). Failures throw <see cref="ApiException"/>.</summary>
public sealed class MaintenanceApiClient : ApiClientBase
{
    public MaintenanceApiClient(HttpClient http) : base(http)
    {
    }

    /// <summary>GET /api/devices/{id}/maintenance: the device's history, newest first. An unknown device is a 404.</summary>
    public Task<IReadOnlyList<MaintenanceLogDto>> GetForDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default)
        => GetAsync<IReadOnlyList<MaintenanceLogDto>>($"api/devices/{deviceId}/maintenance", cancellationToken);

    /// <summary>POST /api/devices/{id}/maintenance. Invalid input is a 400, a decommissioned device a 409.</summary>
    public Task<MaintenanceLogDto> LogAsync(Guid deviceId, LogMaintenanceRequest request, CancellationToken cancellationToken = default)
        => PostAsync<LogMaintenanceRequest, MaintenanceLogDto>($"api/devices/{deviceId}/maintenance", request, cancellationToken);
}
