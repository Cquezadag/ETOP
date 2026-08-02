using ETOP.Application.Common.Interfaces;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.UpdateUserRole;

public class UpdateUserRoleCommandHandler : IRequestHandler<UpdateUserRoleCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateUserRoleCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateUserRoleCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Set<User>()
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        var currentRoleIds = user.Roles.Select(r => r.Id).ToHashSet();
        var newRoleIds = request.RoleIds.ToHashSet();

        var rolesToAdd = await _context.Set<Role>()
            .Where(r => newRoleIds.Contains(r.Id) && !currentRoleIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        var rolesToRemove = user.Roles
            .Where(r => !newRoleIds.Contains(r.Id))
            .ToList();

        foreach (var role in rolesToAdd)
        {
            user.AddRole(role);
        }

        foreach (var role in rolesToRemove)
        {
            user.RemoveRole(role);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
