using ETOP.Domain.Common;
using ETOP.Domain.Organizations.Enums;
using ETOP.Domain.Organizations.Events;
using ETOP.Domain.Organizations.ValueObjects;

namespace ETOP.Domain.Organizations.Entities;

public class Organization : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public Slug Slug { get; private set; } = null!;
    public SubscriptionPlan Plan { get; private set; }
    public OrganizationStatus Status { get; private set; }

    private readonly List<Tenant> _tenants = new();
    public IReadOnlyCollection<Tenant> Tenants => _tenants.AsReadOnly();

    private Organization() { }

    public Organization(string name, Slug slug, SubscriptionPlan plan = SubscriptionPlan.Free) : base()
    {
        Guard.NotNullOrEmpty(name, nameof(name));
        Guard.NotNull(slug, nameof(slug));

        Name = name;
        Slug = slug;
        Plan = plan;
        Status = OrganizationStatus.Active;

        AddDomainEvent(new OrganizationCreated(Id, name, slug.Value));

        var defaultTenant = new Tenant(Id, "Default");
        _tenants.Add(defaultTenant);
    }

    public void UpdateName(string name)
    {
        Guard.NotNullOrEmpty(name, nameof(name));
        Name = name;
        AddDomainEvent(new OrganizationUpdated(Id));
    }

    public void UpdatePlan(SubscriptionPlan plan)
    {
        Plan = plan;
        AddDomainEvent(new OrganizationUpdated(Id));
    }

    public void Suspend()
    {
        Status = OrganizationStatus.Suspended;
        AddDomainEvent(new OrganizationSuspended(Id));
    }

    public void Activate()
    {
        Status = OrganizationStatus.Active;
    }

    public void AddTenant(string name)
    {
        Guard.NotNullOrEmpty(name, nameof(name));
        var tenant = new Tenant(Id, name);
        _tenants.Add(tenant);
    }

    public Tenant? GetTenant(Guid tenantId)
    {
        return _tenants.FirstOrDefault(t => t.Id == tenantId);
    }

    public bool HasTenant(Guid tenantId)
    {
        return _tenants.Any(t => t.Id == tenantId);
    }
}
