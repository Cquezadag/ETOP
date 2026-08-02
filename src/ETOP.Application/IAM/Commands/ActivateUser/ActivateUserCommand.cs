using MediatR;

namespace ETOP.Application.IAM.Commands.ActivateUser;

public class ActivateUserCommand : IRequest<Unit>
{
    public Guid UserId { get; set; }
}
