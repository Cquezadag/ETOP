using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Domain.Devices.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.EventHandlers;

public class CommandCompletedHandler : INotificationHandler<DomainEventNotification<CommandCompletedEvent>>
{
    private readonly ILogger<CommandCompletedHandler> _logger;

    public CommandCompletedHandler(ILogger<CommandCompletedHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(DomainEventNotification<CommandCompletedEvent> notification, CancellationToken cancellationToken)
    {
        var evt = notification.DomainEvent;

        _logger.LogInformation("Command {CommandId} completed on device {DeviceId}: {CommandType} - Success={Success}",
            evt.CommandId, evt.DeviceId, evt.CommandType, evt.Success);

        return Task.CompletedTask;
    }
}
