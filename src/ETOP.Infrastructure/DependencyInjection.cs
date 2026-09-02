using System.Net;
using System.Net.Mail;
using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Connections;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Devices.Services;
using ETOP.Application.IAM.Interfaces;
using ETOP.Application.Incidents;
using ETOP.Application.NotificationPreferences;
using ETOP.Application.Notifications;
using ETOP.Application.AlertRules;
using ETOP.Application.Rules;
using ETOP.Application.Telemetry;
using ETOP.Infrastructure.Middleware;
using ETOP.Infrastructure.Persistence;
using ETOP.Infrastructure.Persistence.Interfaces;
using ETOP.Infrastructure.Persistence.Repositories;
using ETOP.Infrastructure.Services;
using ETOP.Infrastructure.Services.Devices;
using ETOP.Infrastructure.Services.Telemetry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();

        // PostgreSQL
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        // Redis
        services.AddSingleton<IRedisConnectionFactory, RedisConnectionFactory>();
        services.AddSingleton<ICacheService, CacheService>();

        // Services
        services.AddSingleton<IDateTime, DateTimeService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        // Memory Cache
        services.AddMemoryCache();

        // IAM
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();

        // Devices - Core
        services.AddSingleton<IConnectionFactory, ConnectionFactory>();
        services.AddSingleton<IConnectionPool, ConnectionPool>();
        services.AddSingleton<IAdapterRegistry, InMemoryAdapterRegistry>();
        services.AddSingleton<IAdapterFactory, AdapterFactory>();
        services.AddScoped<IDeviceAdapter, NullDeviceAdapter>();
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<ITelemetryNormalizer, TelemetryNormalizer>();
        services.AddScoped<IAdapterHealthChecker, AdapterHealthChecker>();

        // Devices - Sprint 4: Runtime Infrastructure
        services.AddSingleton<IAdapterLoader, AdapterLoader>();
        services.AddSingleton<IAdapterHost, AdapterHost>();
        services.AddSingleton<ILifecycleManager, AdapterLifecycleManager>();
        services.AddSingleton<IConnectionManager, ConnectionManager>();
        services.AddSingleton<ISessionManager, SessionManager>();
        services.AddSingleton<ICommandSerialization, CommandSerializer>();
        services.AddSingleton<IConfigValidator, ConfigValidator>();
        services.AddSingleton<IManifestManager, ManifestManager>();
        services.AddSingleton<IAdapterDiagnostics, AdapterDiagnostics>();
        services.AddScoped<IHealthMonitor, HealthMonitor>();

        // Telemetry - Sprint 6: Observability Pipeline
        services.AddScoped<ITelemetryRepository, TelemetryRepository>();
        services.AddScoped<ITelemetryIngestionService, TelemetryIngestionPipeline>();
        services.AddScoped<IRuleEvaluator, RuleEvaluator>();
        services.AddScoped<IAlertRuleService, AlertRuleService>();
        services.AddScoped<IIncidentService, IncidentService>();
        services.AddScoped<INotificationPreferenceService, NotificationPreferenceService>();
        services.AddScoped<INotificationService, NotificationService>();

        // Notification Channels
        services.AddSingleton<INotificationChannel, ConsoleNotificationChannel>();
        services.AddSingleton<INotificationChannel>(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<WebhookNotificationChannel>>();
            var httpClient = new HttpClient();
            var webhookUrl = configuration.GetValue<string>("Notifications:Webhook:Url") ?? string.Empty;
            return new WebhookNotificationChannel(httpClient, webhookUrl, logger);
        });
        services.AddSingleton<INotificationChannel>(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<EmailNotificationChannel>>();
            var smtpHost = configuration.GetValue<string>("Notifications:Email:SmtpHost") ?? "localhost";
            var smtpPort = configuration.GetValue<int>("Notifications:Email:SmtpPort", 587);
            var smtpUser = configuration.GetValue<string>("Notifications:Email:SmtpUser") ?? string.Empty;
            var smtpPassword = configuration.GetValue<string>("Notifications:Email:SmtpPassword") ?? string.Empty;
            var fromAddress = configuration.GetValue<string>("Notifications:Email:FromAddress") ?? "noreply@etop.local";

            var smtpClient = new SmtpClient(smtpHost)
            {
                Port = smtpPort,
                Credentials = string.IsNullOrEmpty(smtpUser)
                    ? CredentialCache.DefaultNetworkCredentials
                    : new NetworkCredential(smtpUser, smtpPassword),
                EnableSsl = true
            };

            return new EmailNotificationChannel(smtpClient, fromAddress, logger);
        });
        services.AddSingleton<INotificationChannel>(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<SlackNotificationChannel>>();
            var httpClient = new HttpClient();
            return new SlackNotificationChannel(httpClient, logger);
        });
        services.AddScoped<IDashboardQueryService, DashboardQueryService>();
        services.AddHostedService<TelemetryProcessorService>();
        services.AddHostedService<DeviceTelemetryPoller>();
        services.AddHostedService<DeviceStatusMonitorService>();
        services.AddHostedService<ETOP.Infrastructure.Services.Scheduling.CallSchedulerService>();
        services.AddScoped<ETOP.Application.Scheduling.IScheduledCallExecutionService, ETOP.Infrastructure.Services.Scheduling.ScheduledCallExecutionService>();
        services.AddScoped<ETOP.Application.Scheduling.IScheduleConflictService, ETOP.Infrastructure.Services.Scheduling.ScheduleConflictService>();

        services.Configure<ETOP.Infrastructure.Recordings.AsteriskAmiConfig>(
            configuration.GetSection("AsteriskAmi"));
        services.AddSingleton<ETOP.Infrastructure.Recordings.IAsteriskAmiClient, ETOP.Infrastructure.Recordings.AsteriskAmiClient>();
        services.AddSingleton<ETOP.Infrastructure.Recordings.ICallRecordingService, ETOP.Infrastructure.Recordings.CallRecordingService>();
        services.AddSingleton<ETOP.Infrastructure.Recordings.IAsteriskCallService, ETOP.Infrastructure.Recordings.AsteriskCallService>();
        services.AddSingleton<ETOP.Infrastructure.Recordings.IRecordingSyncService, ETOP.Infrastructure.Recordings.SshRecordingSyncService>();
        services.Configure<ETOP.Infrastructure.Recordings.AsteriskCallConfig>(
            configuration.GetSection("AsteriskCall"));
        services.AddHostedService<ETOP.Infrastructure.Recordings.AsteriskAmiHostedService>();

        return services;
    }

    public static IApplicationBuilder UseInfrastructure(this IApplicationBuilder app)
    {
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        return app;
    }
}
