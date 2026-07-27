using ETOP.Application.Common.Models;
using ETOP.Application.RealTime.DTOs;
using ETOP.Application.RealTime.Interfaces;
using ETOP.Domain.Devices.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.RealTime.Services;

public class TelemetryBroadcastHandler : INotificationHandler<DomainEventNotification<TelemetryReceivedEvent>>
{
    private readonly ITelemetryBroadcaster _broadcaster;
    private readonly ILogger<TelemetryBroadcastHandler> _logger;

    public TelemetryBroadcastHandler(ITelemetryBroadcaster broadcaster, ILogger<TelemetryBroadcastHandler> logger)
    {
        _broadcaster = broadcaster;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<TelemetryReceivedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogDebug(
            "Handling TelemetryReceived for broadcast: DeviceId={DeviceId}, Stream={Stream}, Metric={Metric}, Value={Value}",
            evt.DeviceId, evt.StreamName, evt.MetricName, evt.Value);

        var update = new TelemetryUpdateDto
        {
            TenantId = Guid.Empty,
            DeviceId = evt.DeviceId,
            Timestamp = evt.Timestamp,
            Metrics = new Dictionary<string, object>
            {
                [evt.MetricName] = evt.Value,
                ["stream"] = evt.StreamName,
                ["unit"] = evt.Unit,
                ["validationStatus"] = evt.ValidationStatus.ToString()
            }
        };

        await _broadcaster.BroadcastTelemetryAsync(update, cancellationToken);
    }
}
