namespace IoTPlatform.Web.Api;

/// <summary>Calls the device endpoints (CONTRACT §3). Failures throw <see cref="ApiException"/>.</summary>
public sealed class DevicesApiClient : ApiClientBase
{
    public DevicesApiClient(HttpClient http) : base(http)
    {
    }

    /// <summary>GET /api/devices, optionally filtered by status.</summary>
    public async Task<IReadOnlyList<DeviceDto>> ListAsync(DeviceStatus? status = null, CancellationToken cancellationToken = default)
    {
        var url = status is null ? "api/devices" : $"api/devices?status={status.Value}";
        return await GetAsync<List<DeviceDto>>(url, cancellationToken);
    }

    /// <summary>GET /api/devices/{id}. An unknown id is a 404 ApiException.</summary>
    public Task<DeviceDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => GetAsync<DeviceDto>($"api/devices/{id}", cancellationToken);

    /// <summary>POST /api/devices. Returns the registered device (status Provisioned).</summary>
    public Task<DeviceDto> RegisterAsync(RegisterDeviceRequest request, CancellationToken cancellationToken = default)
        => PostAsync<RegisterDeviceRequest, DeviceDto>("api/devices", request, cancellationToken);

    /// <summary>POST /api/devices/{id}/status. A forbidden transition is a 409 ApiException.</summary>
    public Task<DeviceDto> ChangeStatusAsync(Guid id, DeviceStatus status, CancellationToken cancellationToken = default)
        => PostAsync<ChangeStatusRequest, DeviceDto>($"api/devices/{id}/status", new ChangeStatusRequest(status), cancellationToken);
}