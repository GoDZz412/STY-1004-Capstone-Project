using IoTPlatform.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IDeviceAssetService, DeviceAssetService>(); // G01

        return services;
    }
}