using IoTPlatform.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace IoTPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IDeviceAssetService, DeviceAssetService>(); // G01
        services.AddScoped<ITelemetryService, TelemetryService>();     // N01
        services.AddScoped<IAlertRuleService, AlertRuleService>();     // N01
        services.AddScoped<IMaintenanceService, MaintenanceService>(); // B03

        return services;
    }
}
