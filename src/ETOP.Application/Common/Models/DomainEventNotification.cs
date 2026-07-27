using ETOP.Domain.Common;
using MediatR;

namespace ETOP.Application.Common.Models;

public class DomainEventNotification<T> : INotification where T : IDomainEvent
{
    public T DomainEvent { get; }

    public DomainEventNotification(T domainEvent)
    {
        DomainEvent = domainEvent;
    }
}
