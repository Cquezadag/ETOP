using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.DTOs;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Queries.GetUsers;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, List<UserDto>>
{
    private readonly IApplicationDbContext _context;

    public GetUsersQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var users = _context.Set<User>().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            users = users.Where(u =>
                u.Email.Value.Contains(request.Search) ||
                u.DisplayName.Contains(request.Search));
        }

        var result = await users
            .OrderBy(u => u.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email.Value,
                DisplayName = u.DisplayName,
                Status = u.Status,
                MfaEnabled = u.MfaEnabled,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync(cancellationToken);

        return result;
    }
}
