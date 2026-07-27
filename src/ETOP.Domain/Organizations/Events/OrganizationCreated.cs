using ETOP.Domain.Common;

namespace ETOP.Domain.Organizations.Events;

public class OrganizationCreated : DomainEvent
{
    public override string EventType => "OrganizationCreated";
    public Guid OrganizationId { get; }
    public string Name { get; }
    public string Slug { get; }

    public OrganizationCreated(Guid organizationId, string name, string slug)
    {
        OrganizationId = organizationId;
        Name = name;
        Slug = slug;
    }
}
