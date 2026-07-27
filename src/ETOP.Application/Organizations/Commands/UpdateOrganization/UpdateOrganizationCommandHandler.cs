using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Organizations.Entities;
using ETOP.Domain.Organizations.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Organizations.Commands.UpdateOrganization;

public class UpdateOrganizationCommandHandler : IRequestHandler<UpdateOrganizationCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateOrganizationCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(UpdateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var organization = await _context.Set<Organization>()
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (organization is null)
            throw new InvalidOperationException("Organization not found.");

        organization.UpdateName(request.Name);

        if (!string.IsNullOrEmpty(request.Plan))
        {
            var plan = Enum.Parse<SubscriptionPlan>(request.Plan, ignoreCase: true);
            organization.UpdatePlan(plan);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
