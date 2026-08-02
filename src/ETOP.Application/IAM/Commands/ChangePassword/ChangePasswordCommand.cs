using MediatR;

namespace ETOP.Application.IAM.Commands.ChangePassword;

public class ChangePasswordCommand : IRequest<Unit>
{
    public Guid UserId { get; set; }
    public string NewPassword { get; set; } = string.Empty;
}
