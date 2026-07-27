using ETOP.Domain.Enums;

namespace ETOP.Application.Organizations.DTOs;

public class TenantDto
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public TenantIsolationLevel IsolationLevel { get; set; }
    public string Status { get; set; } = string.Empty;
}
