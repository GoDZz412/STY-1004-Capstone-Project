using Microsoft.Extensions.Options;

namespace IoTPlatform.Web.Api;

public static class ApiServiceCollectionExtensions
{
    /// <summary>Binds and validates Api:BaseUrl. Call once in Program.cs.</summary>
    public static IServiceCollection AddApiOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiOptions>()
            .Bind(configuration.GetSection(ApiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Registers a typed HttpClient for an API client class: base address and timeout come from <see cref="ApiOptions"/>.
    /// Phase 2: <c>builder.Services.AddApiClient&lt;DeviceApiClient&gt;();</c>
    /// </summary>
    public static IHttpClientBuilder AddApiClient<TClient>(this IServiceCollection services)
        where TClient : ApiClientBase
    {
        return services.AddHttpClient<TClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ApiOptions>>().Value;

            // The trailing slash keeps relative URLs like "api/devices" under the base address.
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
    }
}