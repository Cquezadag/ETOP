using ETOP.Application.Telemetry;
using ETOP.Application.Rules;
using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using ETOP.Application.Notifications;
using ETOP.Domain.Devices.Entities;
using ETOP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class TelemetryProcessorService : BackgroundService, ITelemetryProcessorService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelemetryProcessorService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);

    public TelemetryProcessorService(
        IServiceScopeFactory scopeFactory,
        ILogger<TelemetryProcessorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Telemetry Processor Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessRecentTelemetryAsync(stoppingToken);
                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in telemetry processor");
                await Task.Delay(_interval, stoppingToken);
            }
        }

        _logger.LogInformation("Telemetry Processor Service stopped");
    }

    private async Task ProcessRecentTelemetryAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITelemetryRepository>();
        var ruleEvaluator = scope.ServiceProvider.GetRequiredService<IRuleEvaluator>();
        var incidentService = scope.ServiceProvider.GetRequiredService<IIncidentService>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var cutoff = DateTime.UtcNow.AddMinutes(-1);
        var recentTelemetry = await repository.GetByDeviceIdAsync(
            Guid.Empty, cutoff, DateTime.UtcNow, 100, cancellationToken);

        foreach (var telemetry in recentTelemetry)
        {
            var violations = await ruleEvaluator.EvaluateAsync(telemetry, cancellationToken);

            foreach (var violation in violations)
            {
                var device = await context.Set<Device>()
                    .FirstOrDefaultAsync(d => d.Id == violation.DeviceId, cancellationToken);

                var tenantId = device?.TenantId ?? Guid.Empty;

                var incident = new Incident(
                    tenantId,
                    violation.DeviceId,
                    violation.RuleName,
                    violation.Message,
                    violation.Severity,
                    violation.RuleId);

                await incidentService.CreateIncidentAsync(incident, cancellationToken);

                await notificationService.SendNotificationAsync(new Notification
                {
                    TenantId = tenantId,
                    Channel = "Console",
                    Recipient = "admin@etop.local",
                    Subject = $"Alert: {violation.RuleName}",
                    Body = violation.Message,
                    Severity = violation.Severity
                }, cancellationToken);
            }
        }
    }
}
