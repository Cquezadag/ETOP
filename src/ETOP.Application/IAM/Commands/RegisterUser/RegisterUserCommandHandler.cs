using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.Interfaces;
using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.RegisterUser;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, Guid>
{
    private readonly IApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterUserCommandHandler(
        IApplicationDbContext context,
        IPasswordHasher passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<Guid> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        var users = _context.Set<User>();

        if (await users.AnyAsync(u => u.Email == email, cancellationToken))
            throw new InvalidOperationException("User registration failed.");

        var passwordHash = PasswordHash.Create(_passwordHasher.HashPassword(request.Password));
        var user = new User(email, request.DisplayName, passwordHash);
        user.Activate();

        users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}
