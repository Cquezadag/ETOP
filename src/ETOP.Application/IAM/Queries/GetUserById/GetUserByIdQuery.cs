using ETOP.Application.IAM.DTOs;
using MediatR;

namespace ETOP.Application.IAM.Queries.GetUserById;

public class GetUserByIdQuery : IRequest<UserDto?>
{
    public Guid UserId { get; set; }
}
