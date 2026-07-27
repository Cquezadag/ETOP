using ETOP.Application.RealTime.Interfaces;
using ETOP.RealTime.Hubs;
using ETOP.RealTime.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ETOP.RealTime.Extensions;

public static class SignalRConfigurationExtensions
{
    public static IServiceCollection AddRealTime(this IServiceCollection services)
    {
        services.AddSignalR(options =>
        {
            options.EnableDetailedErrors = false;
            options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
            options.MaximumReceiveMessageSize = 32 * 1024;
        });

        services.AddSingleton<ITelemetryBroadcaster, TelemetryBroadcaster>();
        services.AddScoped<IDeviceAccessValidator, DeviceAccessValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapRealTimeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHub<TelemetryHub>("/hubs/telemetry");
        return endpoints;
    }
}
