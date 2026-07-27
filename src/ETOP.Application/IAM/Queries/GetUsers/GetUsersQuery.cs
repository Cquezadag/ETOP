using ETOP.Application.IAM.DTOs;
using MediatR;

namespace ETOP.Application.IAM.Queries.GetUsers;

public class GetUsersQuery : IRequest<List<UserDto>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
}
