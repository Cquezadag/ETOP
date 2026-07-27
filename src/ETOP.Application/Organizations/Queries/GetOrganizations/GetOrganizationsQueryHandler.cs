using ETOP.Application.Common.Interfaces;
using ETOP.Application.Organizations.DTOs;
using ETOP.Domain.Organizations.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Organizations.Queries.GetOrganizations;

public class GetOrganizationsQueryHandler : IRequestHandler<GetOrganizationsQuery, List<OrganizationDto>>
{
    private readonly IApplicationDbContext _context;

    public GetOrganizationsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<OrganizationDto>> Handle(GetOrganizationsQuery request, CancellationToken cancellationToken)
    {
        var organizations = _context.Set<Organization>().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            organizations = organizations.Where(o =>
                o.Name.Contains(request.Search) ||
                o.Slug.Value.Contains(request.Search));
        }

        var result = await organizations
            .OrderBy(o => o.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(o => new OrganizationDto
            {
                Id = o.Id,
                Name = o.Name,
                Slug = o.Slug.Value,
                Plan = o.Plan,
                Status = o.Status,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return result;
    }
}
