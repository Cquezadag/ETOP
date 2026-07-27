using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Domain.Devices.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.EventHandlers;

public class CommandFailedHandler : INotificationHandler<DomainEventNotification<CommandFailedEvent>>
{
    private readonly ILogger<CommandFailedHandler> _logger;

    public CommandFailedHandler(ILogger<CommandFailedHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(DomainEventNotification<CommandFailedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogWarning("Command {CommandId} failed on device {DeviceId}: {CommandType} - Error: {Error} ({ErrorCode})",
            evt.CommandId, evt.DeviceId, evt.CommandType, evt.Error, evt.ErrorCode);

        return Task.CompletedTask;
    }
}
