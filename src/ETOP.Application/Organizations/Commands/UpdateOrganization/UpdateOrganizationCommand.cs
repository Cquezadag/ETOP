using MediatR;

namespace ETOP.Application.Organizations.Commands.UpdateOrganization;

public class UpdateOrganizationCommand : IRequest
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Plan { get; set; }
}
