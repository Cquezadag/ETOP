using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Organizations.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Organizations.Commands.SuspendOrganization;

public class SuspendOrganizationCommandHandler : IRequestHandler<SuspendOrganizationCommand>
{
    private readonly IApplicationDbContext _context;

    public SuspendOrganizationCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(SuspendOrganizationCommand request, CancellationToken cancellationToken)
    {
        var organization = await _context.Set<Organization>()
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (organization is null)
            throw new InvalidOperationException("Organization not found.");

        organization.Suspend();
        await _context.SaveChangesAsync(cancellationToken);
    }
}
