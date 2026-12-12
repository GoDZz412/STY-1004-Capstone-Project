namespace IoTPlatform.Web.Api;

/// <summary>
/// Reference client for G02 and the pattern to copy in Phase 2: inherit <see cref="ApiClientBase"/>,
/// take an HttpClient, call the base helpers, register with AddApiClient in Program.cs.
/// </summary>
public sealed class HealthApiClient : ApiClientBase
{
    public HealthApiClient(HttpClient http) : base(http)
    {
    }

    /// <summary>GET /health. Returns the status text, for example "Healthy".</summary>
    public Task<string> GetStatusAsync(CancellationToken cancellationToken = default)
        => GetStringAsync("health", cancellationToken);
}