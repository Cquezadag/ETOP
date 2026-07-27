using ETOP.Application.Common.Models;
using ETOP.Application.Incidents;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using ETOP.Application.Notifications;
using ETOP.Application.RealTime.DTOs;
using ETOP.Application.RealTime.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.Alerting.Services;

public class AlertBroadcastHandler :
    INotificationHandler<DomainEventNotification<Events.TelemetryThresholdExceededEvent>>,
    INotificationHandler<DomainEventNotification<Events.DeviceOfflineDetectedEvent>>,
    INotificationHandler<DomainEventNotification<Events.SignalQualityChangedEvent>>
{
    private readonly ITelemetryBroadcaster _broadcaster;
    private readonly IIncidentService _incidentService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<AlertBroadcastHandler> _logger;

    public AlertBroadcastHandler(
        ITelemetryBroadcaster broadcaster,
        IIncidentService incidentService,
        INotificationService notificationService,
        ILogger<AlertBroadcastHandler> logger)
    {
        _broadcaster = broadcaster;
        _incidentService = incidentService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<Events.TelemetryThresholdExceededEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogWarning(
            "Threshold exceeded: Device {DeviceId}, Metric {Metric}, Value {Value} > Threshold {Threshold}",
            evt.DeviceId, evt.MetricName, evt.ActualValue, evt.Threshold);

        var update = new TelemetryUpdateDto
        {
            TenantId = evt.TenantId,
            DeviceId = evt.DeviceId,
            Timestamp = DateTime.UtcNow,
            Metrics = new Dictionary<string, object>
            {
                ["alertType"] = "ThresholdExceeded",
                ["ruleId"] = evt.RuleId,
                ["metricName"] = evt.MetricName,
                ["actualValue"] = evt.ActualValue,
                ["threshold"] = evt.Threshold,
                ["severity"] = evt.Severity
            }
        };

        await _broadcaster.BroadcastTelemetryAsync(update, cancellationToken);

        await _notificationService.SendNotificationAsync(new Notification
        {
            TenantId = evt.TenantId,
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = $"Alert: {evt.RuleId} - {evt.MetricName}",
            Body = $"Device {evt.DeviceId}: {evt.MetricName}={evt.ActualValue} exceeds threshold {evt.Threshold}",
            Severity = evt.Severity,
            Metadata = new Dictionary<string, string> { ["ruleId"] = evt.RuleId }
        }, cancellationToken);
    }

    public async Task Handle(DomainEventNotification<Events.DeviceOfflineDetectedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogWarning(
            "Device offline detected: Device {DeviceId}, Last seen: {LastSeen}, Duration: {Duration}",
            evt.DeviceId, evt.LastSeenAt, evt.OfflineDuration);

        var incident = new Incident(
            evt.TenantId,
            evt.DeviceId,
            "Device Offline",
            $"Device has been offline for {evt.OfflineDuration.TotalMinutes:F0} minutes. Last seen: {evt.LastSeenAt:u}",
            evt.OfflineDuration.TotalMinutes > 30 ? "Critical" : "High",
            "DEVICE_OFFLINE");

        await _incidentService.CreateIncidentAsync(incident, cancellationToken);

        var update = new TelemetryUpdateDto
        {
            TenantId = evt.TenantId,
            DeviceId = evt.DeviceId,
            Timestamp = DateTime.UtcNow,
            Metrics = new Dictionary<string, object>
            {
                ["alertType"] = "DeviceOffline",
                ["lastSeenAt"] = evt.LastSeenAt,
                ["offlineMinutes"] = evt.OfflineDuration.TotalMinutes,
                ["severity"] = incident.Severity
            }
        };

        await _broadcaster.BroadcastTelemetryAsync(update, cancellationToken);

        await _notificationService.SendNotificationAsync(new Notification
        {
            TenantId = evt.TenantId,
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = $"Device Offline: {evt.DeviceId}",
            Body = $"Device has been offline for {evt.OfflineDuration.TotalMinutes:F0} minutes. Last seen: {evt.LastSeenAt:u}",
            Severity = incident.Severity,
            Metadata = new Dictionary<string, string> { ["ruleId"] = "DEVICE_OFFLINE" }
        }, cancellationToken);
    }

    public async Task Handle(DomainEventNotification<Events.SignalQualityChangedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogInformation(
            "Signal quality changed: Device {DeviceId}, RSSI {Previous} -> {Current} ({Level})",
            evt.DeviceId, evt.PreviousRssi, evt.CurrentRssi, evt.QualityLevel);

        var update = new TelemetryUpdateDto
        {
            TenantId = evt.TenantId,
            DeviceId = evt.DeviceId,
            Timestamp = DateTime.UtcNow,
            Metrics = new Dictionary<string, object>
            {
                ["alertType"] = "SignalQualityChanged",
                ["previousRssi"] = evt.PreviousRssi,
                ["currentRssi"] = evt.CurrentRssi,
                ["qualityLevel"] = evt.QualityLevel
            }
        };

        await _broadcaster.BroadcastTelemetryAsync(update, cancellationToken);
    }
}
