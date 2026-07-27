using ETOP.Application.Common.Interfaces;
using ETOP.Application.Common.Models;
using ETOP.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ETOP.Application.EventBus;

public class InMemoryEventBus : IDomainEventService
{
    private readonly IPublisher _publisher;
    private readonly ILogger<InMemoryEventBus> _logger;

    public InMemoryEventBus(IPublisher publisher, ILogger<InMemoryEventBus> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Publishing domain event: {EventType}", domainEvent.EventType);
        await _publisher.Publish(new DomainEventNotification<IDomainEvent>(domainEvent), cancellationToken);
    }
}
