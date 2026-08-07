using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.DTOs;
using ETOP.Domain.IAM.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Queries.GetUserById;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    private readonly IApplicationDbContext _context;

    public GetUserByIdQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _context.Set<User>()
            .Include(u => u.Roles)
            .ThenInclude(r => r.Permissions)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (user is null)
            return null;

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email.Value,
            DisplayName = user.DisplayName,
            Status = user.Status,
            MfaEnabled = user.MfaEnabled,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            Theme = user.Theme,
            Language = user.Language,
            Roles = user.Roles.Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                Permissions = r.Permissions.Select(p => p.Name).ToList()
            }).ToList()
        };
    }
}
