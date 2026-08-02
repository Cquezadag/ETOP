using ETOP.Application.Common.Interfaces;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Commands.ActivateUser;

public class ActivateUserCommandHandler : IRequestHandler<ActivateUserCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public ActivateUserCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(ActivateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Set<User>()
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        user.Activate();
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
