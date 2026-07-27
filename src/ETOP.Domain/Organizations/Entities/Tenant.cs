using ETOP.Domain.Common;
using ETOP.Domain.Enums;

namespace ETOP.Domain.Organizations.Entities;

public class Tenant : Entity
{
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public TenantIsolationLevel IsolationLevel { get; private set; }
    public TenantStatus Status { get; private set; }

    private Tenant() { }

    public Tenant(Guid organizationId, string name, TenantIsolationLevel isolationLevel = TenantIsolationLevel.Shared) : base()
    {
        Guard.NotEmpty(organizationId, nameof(organizationId));
        Guard.NotNullOrEmpty(name, nameof(name));

        OrganizationId = organizationId;
        Name = name;
        IsolationLevel = isolationLevel;
        Status = TenantStatus.Active;
    }

    public void Suspend()
    {
        Status = TenantStatus.Suspended;
    }

    public void Activate()
    {
        Status = TenantStatus.Active;
    }

    public void UpdateIsolationLevel(TenantIsolationLevel newLevel)
    {
        IsolationLevel = newLevel;
    }
}

public enum TenantStatus
{
    Active = 0,
    Suspended = 1,
    Inactive = 2
}
