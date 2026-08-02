using MediatR;

namespace ETOP.Application.IAM.Commands.DeactivateUser;

public class DeactivateUserCommand : IRequest<Unit>
{
    public Guid UserId { get; set; }
}
