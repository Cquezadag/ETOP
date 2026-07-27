using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Domain.Devices.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.EventHandlers;

public class AdapterHealthChangedHandler : INotificationHandler<DomainEventNotification<AdapterHealthChangedEvent>>
{
    private readonly ILogger<AdapterHealthChangedHandler> _logger;

    public AdapterHealthChangedHandler(ILogger<AdapterHealthChangedHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(DomainEventNotification<AdapterHealthChangedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogInformation("Adapter {AdapterId} health changed: {OldStatus} → {NewStatus} ({Message})",
            evt.AdapterId, evt.OldStatus, evt.NewStatus, evt.Message);

        return Task.CompletedTask;
    }
}
