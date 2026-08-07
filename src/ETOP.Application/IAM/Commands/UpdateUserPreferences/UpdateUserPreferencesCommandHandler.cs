using ETOP.Application.Common.Interfaces;
using ETOP.Domain.IAM.Entities;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace ETOP.Application.IAM.Commands.UpdateUserPreferences;

public class UpdateUserPreferencesCommandHandler : IRequestHandler<UpdateUserPreferencesCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateUserPreferencesCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(UpdateUserPreferencesCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Set<User>().FindAsync(new object[] { request.UserId }, cancellationToken);
        if (user == null)
            throw new Exception("User not found");

        user.UpdatePreferences(request.Theme, request.Language);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
