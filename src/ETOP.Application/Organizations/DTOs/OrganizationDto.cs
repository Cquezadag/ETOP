using ETOP.Domain.Organizations.Enums;

namespace ETOP.Application.Organizations.DTOs;

public class OrganizationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public SubscriptionPlan Plan { get; set; }
    public OrganizationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<TenantDto> Tenants { get; set; } = new();
}
