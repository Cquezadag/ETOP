using MediatR;

namespace ETOP.Application.IAM.Commands.CreateRole;

public class CreateRoleCommand : IRequest<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
