using ETOP.Application.IAM.DTOs;
using ETOP.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Queries.GetAllPermissions;

public class GetAllPermissionsQueryHandler : IRequestHandler<GetAllPermissionsQuery, List<PermissionDto>>
{
    private readonly IApplicationDbContext _dbContext;

    public GetAllPermissionsQueryHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<PermissionDto>> Handle(GetAllPermissionsQuery request, CancellationToken cancellationToken)
    {
        var permissions = await _dbContext.Set<ETOP.Domain.IAM.Entities.Permission>()
            .OrderBy(p => p.Name)
            .Select(p => new PermissionDto
            {
                Name = p.Name,
                Description = p.Description
            })
            .ToListAsync(cancellationToken);

        return permissions;
    }
}
