using ETOP.Application.Common.Interfaces;
using ETOP.Application.Organizations.DTOs;
using ETOP.Domain.Organizations.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Organizations.Queries.GetOrganizationById;

public class GetOrganizationByIdQueryHandler : IRequestHandler<GetOrganizationByIdQuery, OrganizationDto>
{
    private readonly IApplicationDbContext _context;

    public GetOrganizationByIdQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OrganizationDto> Handle(GetOrganizationByIdQuery request, CancellationToken cancellationToken)
    {
        var organization = await _context.Set<Organization>()
            .Include(o => o.Tenants)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (organization is null)
            throw new InvalidOperationException("Organization not found.");

        return new OrganizationDto
        {
            Id = organization.Id,
            Name = organization.Name,
            Slug = organization.Slug.Value,
            Plan = organization.Plan,
            Status = organization.Status,
            CreatedAt = organization.CreatedAt,
            UpdatedAt = organization.UpdatedAt,
            Tenants = organization.Tenants.Select(t => new TenantDto
            {
                Id = t.Id,
                OrganizationId = t.OrganizationId,
                Name = t.Name,
                IsolationLevel = t.IsolationLevel,
                Status = t.Status.ToString()
            }).ToList()
        };
    }
}
