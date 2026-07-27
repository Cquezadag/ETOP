using MediatR;

namespace ETOP.Application.Organizations.Commands.SuspendOrganization;

public class SuspendOrganizationCommand : IRequest
{
    public Guid Id { get; set; }
}
