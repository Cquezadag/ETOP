using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Application.Rules;
using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using ETOP.Application.Notifications;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.EventHandlers;

public class TelemetryReceivedHandler : INotificationHandler<DomainEventNotification<TelemetryReceivedEvent>>
{
    private readonly IRuleEvaluator _ruleEvaluator;
    private readonly IIncidentService _incidentService;
    private readonly INotificationService _notificationService;
    private readonly IApplicationDbContext _context;
    private readonly ILogger<TelemetryReceivedHandler> _logger;

    public TelemetryReceivedHandler(
        IRuleEvaluator ruleEvaluator,
        IIncidentService incidentService,
        INotificationService notificationService,
        IApplicationDbContext context,
        ILogger<TelemetryReceivedHandler> logger)
    {
        _ruleEvaluator = ruleEvaluator;
        _incidentService = incidentService;
        _notificationService = notificationService;
        _context = context;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<TelemetryReceivedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogInformation("Processing TelemetryReceived for device {DeviceId}: {Stream}.{Metric}={Value}",
            evt.DeviceId, evt.StreamName, evt.MetricName, evt.Value);

        var device = await _context.Set<Device>()
            .FirstOrDefaultAsync(d => d.Id == evt.DeviceId, cancellationToken);

        if (device == null)
        {
            _logger.LogWarning("Device {DeviceId} not found. Skipping telemetry processing.", evt.DeviceId);
            return;
        }

        var tenantId = device.TenantId;

        var telemetry = new TelemetryStream(
            evt.DeviceId, evt.StreamName, evt.MetricName, evt.Value, evt.Unit, evt.Timestamp);

        var violations = await _ruleEvaluator.EvaluateAsync(telemetry, cancellationToken);

        foreach (var violation in violations)
        {
            _logger.LogWarning("Rule violation detected: {RuleName} for device {DeviceId} (Tenant {TenantId})",
                violation.RuleName, violation.DeviceId, tenantId);

            var incident = new Incident(
                tenantId,
                violation.DeviceId,
                violation.RuleName,
                violation.Message,
                violation.Severity,
                violation.RuleId);

            await _incidentService.CreateIncidentAsync(incident, cancellationToken);

            await _notificationService.SendNotificationAsync(new Notification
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
