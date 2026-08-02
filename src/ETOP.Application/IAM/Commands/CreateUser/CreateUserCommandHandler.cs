using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.Interfaces;
using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Guid>
{
    private readonly IApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(IApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        var users = _context.Set<User>();

        if (await users.AnyAsync(u => u.Email == email, cancellationToken))
            throw new InvalidOperationException("A user with this email already exists.");

        var passwordHash = PasswordHash.Create(_passwordHasher.HashPassword(request.Password));
        var user = new User(email, request.DisplayName, passwordHash);
        user.Activate();

        if (request.RoleIds.Any())
        {
            var roles = await _context.Set<Role>()
                .Where(r => request.RoleIds.Contains(r.Id))
                .ToListAsync(cancellationToken);

            foreach (var role in roles)
            {
                user.AddRole(role);
            }
        }

        users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}
