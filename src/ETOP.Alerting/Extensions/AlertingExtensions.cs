using ETOP.Application.Alerting;
using ETOP.Alerting.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ETOP.Alerting.Extensions;

public static class AlertingExtensions
{
    public static IServiceCollection AddAlerting(this IServiceCollection services)
    {
        services.AddScoped<IAlertService, AlertService>();
        services.AddHostedService<DeviceOfflineDetector>();

        return services;
    }
}
