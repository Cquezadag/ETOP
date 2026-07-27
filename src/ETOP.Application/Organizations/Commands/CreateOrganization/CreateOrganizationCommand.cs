using MediatR;

namespace ETOP.Application.Organizations.Commands.CreateOrganization;

public class CreateOrganizationCommand : IRequest<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Plan { get; set; } = "Free";
}
