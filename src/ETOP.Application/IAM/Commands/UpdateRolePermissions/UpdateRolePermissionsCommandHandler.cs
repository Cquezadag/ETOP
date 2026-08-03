using ETOP.Application.Common.Interfaces;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.UpdateRolePermissions;

public class UpdateRolePermissionsCommandHandler : IRequestHandler<UpdateRolePermissionsCommand>
{
    private readonly IApplicationDbContext _dbContext;

    public UpdateRolePermissionsCommandHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var role = await _dbContext.Set<Role>()
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Id == request.RoleId, cancellationToken);

        if (role == null)
            throw new InvalidOperationException("Role not found.");

        var allPermissions = await _dbContext.Set<Permission>().ToListAsync(cancellationToken);
        
        var requestedPermissions = allPermissions
            .Where(p => request.Permissions.Contains(p.Name))
            .ToList();

        // Remove unassigned permissions
        var currentPermissions = role.Permissions.ToList();
        foreach (var perm in currentPermissions)
        {
            if (!requestedPermissions.Any(p => p.Id == perm.Id))
            {
                role.RemovePermission(perm);
            }
        }

        // Add new permissions
        foreach (var perm in requestedPermissions)
        {
            if (!role.Permissions.Any(p => p.Id == perm.Id))
            {
                role.AddPermission(perm);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
