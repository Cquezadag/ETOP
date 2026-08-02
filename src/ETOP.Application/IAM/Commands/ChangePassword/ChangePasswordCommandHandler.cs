using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.Interfaces;
using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.ChangePassword;

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, Unit>
{
    private readonly IApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;

    public ChangePasswordCommandHandler(IApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<Unit> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Set<User>()
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        var passwordHash = PasswordHash.Create(_passwordHasher.HashPassword(request.NewPassword));
        user.UpdatePassword(passwordHash);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
