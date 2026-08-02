using MediatR;

namespace ETOP.Application.IAM.Commands.UpdateUserRole;

public class UpdateUserRoleCommand : IRequest<Unit>
{
    public Guid UserId { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}
