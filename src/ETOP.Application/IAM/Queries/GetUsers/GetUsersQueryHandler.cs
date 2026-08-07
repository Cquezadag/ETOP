using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.DTOs;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Queries.GetUsers;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PaginatedUsersResult>
{
    private readonly IApplicationDbContext _context;

    public GetUsersQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PaginatedUsersResult> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Set<User>()
            .Include(u => u.Roles)
            .ThenInclude(r => r.Permissions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(u =>
                u.Email.Value.Contains(request.Search) ||
                u.DisplayName.Contains(request.Search));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(u => u.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedUsersResult
        {
            Users = users.Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email.Value,
                DisplayName = u.DisplayName,
                Status = u.Status,
                MfaEnabled = u.MfaEnabled,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                Theme = u.Theme,
                Language = u.Language,
                Roles = u.Roles.Select(r => new RoleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    Permissions = r.Permissions.Select(p => p.Name).ToList()
                }).ToList()
            }).ToList(),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }
}
