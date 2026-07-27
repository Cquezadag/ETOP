using ETOP.Domain.Common;

namespace ETOP.Domain.Organizations.Events;

public class OrganizationUpdated : DomainEvent
{
    public override string EventType => "OrganizationUpdated";
    public Guid OrganizationId { get; }

    public OrganizationUpdated(Guid organizationId)
    {
        OrganizationId = organizationId;
    }
}
