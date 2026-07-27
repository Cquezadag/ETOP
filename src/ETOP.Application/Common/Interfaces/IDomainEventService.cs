using ETOP.Domain.Common;

namespace ETOP.Application.Common.Interfaces;

public interface IDomainEventService
{
    Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
