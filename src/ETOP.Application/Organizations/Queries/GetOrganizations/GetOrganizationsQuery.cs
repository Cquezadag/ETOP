using ETOP.Application.Organizations.DTOs;
using MediatR;

namespace ETOP.Application.Organizations.Queries.GetOrganizations;

public class GetOrganizationsQuery : IRequest<List<OrganizationDto>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
}
