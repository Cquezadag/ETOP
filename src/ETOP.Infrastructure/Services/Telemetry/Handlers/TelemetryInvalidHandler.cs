using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Domain.Devices.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.EventHandlers;

public class TelemetryInvalidHandler : INotificationHandler<DomainEventNotification<TelemetryInvalidEvent>>
{
    private readonly ILogger<TelemetryInvalidHandler> _logger;

    public TelemetryInvalidHandler(ILogger<TelemetryInvalidHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(DomainEventNotification<TelemetryInvalidEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogWarning("Invalid telemetry from device {DeviceId} on stream {Stream}: {Reason}",
            evt.DeviceId, evt.StreamName, evt.Reason);

        return Task.CompletedTask;
    }
}
