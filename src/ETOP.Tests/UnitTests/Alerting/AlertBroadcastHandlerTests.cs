using ETOP.Alerting.Events;
using ETOP.Alerting.Services;
using ETOP.Application.Common.Models;
using ETOP.Application.Incidents;
using ETOP.Application.Notifications;
using ETOP.Application.RealTime.Interfaces;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

using global::ETOP.Application.RealTime.DTOs;

namespace ETOP.Tests.UnitTests.Alerting;

public class AlertBroadcastHandlerTests
{
    private readonly Mock<ITelemetryBroadcaster> _broadcasterMock;
    private readonly Mock<IIncidentService> _incidentServiceMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly AlertBroadcastHandler _handler;

    public AlertBroadcastHandlerTests()
    {
        _broadcasterMock = new Mock<ITelemetryBroadcaster>();
        _incidentServiceMock = new Mock<IIncidentService>();
        _notificationServiceMock = new Mock<INotificationService>();
        _handler = new AlertBroadcastHandler(
            _broadcasterMock.Object,
            _incidentServiceMock.Object,
            _notificationServiceMock.Object,
            NullLogger<AlertBroadcastHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ThresholdExceeded_ShouldBroadcastTelemetry_AndSendNotification()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var evt = new TelemetryThresholdExceededEvent(
            tenantId, deviceId, "LOW_RSSI", "rssi", 5.0, 10.0, "High");
        var notification = new DomainEventNotification<TelemetryThresholdExceededEvent>(evt);

        await _handler.Handle(notification, CancellationToken.None);

        _broadcasterMock.Verify(b => b.BroadcastTelemetryAsync(
            It.Is<TelemetryUpdateDto>(u =>
                u.TenantId == tenantId &&
                u.DeviceId == deviceId &&
                u.Metrics.ContainsKey("alertType") &&
                (string)u.Metrics["alertType"] == "ThresholdExceeded" &&
                (string)u.Metrics["ruleId"] == "LOW_RSSI"),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationServiceMock.Verify(n => n.SendNotificationAsync(
            It.Is<Notification>(not =>
                not.TenantId == tenantId &&
                not.Severity == "High"),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_DeviceOffline_ShouldCreateIncident_AndBroadcast()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var lastSeen = DateTime.UtcNow.AddMinutes(-10);
        var duration = TimeSpan.FromMinutes(10);

        var evt = new DeviceOfflineDetectedEvent(tenantId, deviceId, lastSeen, duration);
        var notification = new DomainEventNotification<DeviceOfflineDetectedEvent>(evt);

        _incidentServiceMock.Setup(s => s.CreateIncidentAsync(It.IsAny<Incident>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Incident i, CancellationToken _) => i);

        await _handler.Handle(notification, CancellationToken.None);

        _incidentServiceMock.Verify(s => s.CreateIncidentAsync(
            It.Is<Incident>(i =>
                i.TenantId == tenantId &&
                i.DeviceId == deviceId &&
                i.Title == "Device Offline" &&
                i.Severity == "High"),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _broadcasterMock.Verify(b => b.BroadcastTelemetryAsync(
            It.Is<TelemetryUpdateDto>(u =>
                u.TenantId == tenantId &&
                u.DeviceId == deviceId &&
                u.Metrics.ContainsKey("alertType") &&
                (string)u.Metrics["alertType"] == "DeviceOffline"),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_DeviceOffline_LongDuration_ShouldBeCritical()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var lastSeen = DateTime.UtcNow.AddMinutes(-45);
        var duration = TimeSpan.FromMinutes(45);

        var evt = new DeviceOfflineDetectedEvent(tenantId, deviceId, lastSeen, duration);
        var notification = new DomainEventNotification<DeviceOfflineDetectedEvent>(evt);

        _incidentServiceMock.Setup(s => s.CreateIncidentAsync(It.IsAny<Incident>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Incident i, CancellationToken _) => i);

        await _handler.Handle(notification, CancellationToken.None);

        _incidentServiceMock.Verify(s => s.CreateIncidentAsync(
            It.Is<Incident>(i => i.Severity == "Critical"),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_SignalQualityChanged_ShouldBroadcast()
    {
        var tenantId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var evt = new SignalQualityChangedEvent(tenantId, deviceId, 20.0, 8.0, "Fair");
        var notification = new DomainEventNotification<SignalQualityChangedEvent>(evt);

        await _handler.Handle(notification, CancellationToken.None);

        _broadcasterMock.Verify(b => b.BroadcastTelemetryAsync(
            It.Is<TelemetryUpdateDto>(u =>
                u.TenantId == tenantId &&
                u.DeviceId == deviceId &&
                u.Metrics.ContainsKey("alertType") &&
                (string)u.Metrics["alertType"] == "SignalQualityChanged" &&
                (double)u.Metrics["previousRssi"] == 20.0 &&
                (double)u.Metrics["currentRssi"] == 8.0),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
