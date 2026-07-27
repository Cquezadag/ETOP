using ETOP.Application.Common.Interfaces;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.CreateRole;

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateRoleCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var roles = _context.Set<Role>();

        if (await roles.AnyAsync(r => r.Name == request.Name, cancellationToken))
            throw new InvalidOperationException($"Role '{request.Name}' already exists.");

        var role = new Role(request.Name, request.Description);
        roles.Add(role);
        await _context.SaveChangesAsync(cancellationToken);

        return role.Id;
    }
}
