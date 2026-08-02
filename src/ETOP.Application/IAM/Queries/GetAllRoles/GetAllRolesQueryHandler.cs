using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.DTOs;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Queries.GetAllRoles;

public class GetAllRolesQueryHandler : IRequestHandler<GetAllRolesQuery, List<RoleDto>>
{
    private readonly IApplicationDbContext _context;

    public GetAllRolesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<RoleDto>> Handle(GetAllRolesQuery request, CancellationToken cancellationToken)
    {
        return await _context.Set<Role>()
            .Include(r => r.Permissions)
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                Permissions = r.Permissions.Select(p => p.Name).ToList()
            })
            .ToListAsync(cancellationToken);
    }
}
