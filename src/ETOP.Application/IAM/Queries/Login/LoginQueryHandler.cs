using ETOP.Application.Common.Interfaces;
using ETOP.Application.IAM.DTOs;
using ETOP.Application.IAM.Interfaces;
using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.Enums;
using ETOP.Domain.IAM.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.IAM.Queries.Login;

public class LoginQueryHandler : IRequestHandler<LoginQuery, AuthResponseDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IDateTime _dateTime;

    public LoginQueryHandler(
        IApplicationDbContext context,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IDateTime dateTime)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _dateTime = dateTime;
    }

    public async Task<AuthResponseDto> Handle(LoginQuery request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        var users = _context.Set<User>();

        var user = await users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash.Hash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (user.Status != UserStatus.Active)
            throw new UnauthorizedAccessException("User account is not active.");

        user.RecordLogin();
        await _context.SaveChangesAsync(cancellationToken);

        var roleIds = user.Roles.Select(r => r.Id).ToList();

        var roles = _context.Set<Role>()
            .Where(r => roleIds.Contains(r.Id))
            .Include(r => r.Permissions)
            .ToList();

        var accessToken = _jwtTokenService.GenerateAccessToken(user, roles);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        var expiresAt = _dateTime.UtcNow.AddMinutes(15);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            User = MapToDto(user)
        };
    }

    private static UserDto MapToDto(User user)
    {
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
