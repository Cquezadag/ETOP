using ETOP.Application.IAM.DTOs;
using MediatR;

namespace ETOP.Application.IAM.Queries.GetUsers;

public class GetUsersQuery : IRequest<PaginatedUsersResult>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
}

public class PaginatedUsersResult
{
    public List<UserDto> Users { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
