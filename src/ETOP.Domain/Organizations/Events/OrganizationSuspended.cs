using ETOP.Domain.Common;

namespace ETOP.Domain.Organizations.Events;

public class OrganizationSuspended : DomainEvent
{
    public override string EventType => "OrganizationSuspended";
    public Guid OrganizationId { get; }

    public OrganizationSuspended(Guid organizationId)
    {
        OrganizationId = organizationId;
    }
}
