using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Organizations.Entities;
using ETOP.Domain.Organizations.Enums;
using ETOP.Domain.Organizations.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Organizations.Commands.CreateOrganization;

public class CreateOrganizationCommandHandler : IRequestHandler<CreateOrganizationCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateOrganizationCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var slug = Slug.Create(request.Slug);
        var organizations = _context.Set<Organization>();

        if (await organizations.AnyAsync(o => o.Slug == slug, cancellationToken))
            throw new InvalidOperationException("Organization with this slug already exists.");

        var plan = Enum.Parse<SubscriptionPlan>(request.Plan, ignoreCase: true);
        var organization = new Organization(request.Name, slug, plan);

        organizations.Add(organization);
        await _context.SaveChangesAsync(cancellationToken);

        return organization.Id;
    }
}
