using ETOP.Domain.IAM.Entities;

namespace ETOP.Application.IAM.Interfaces;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user, IEnumerable<Role> roles);
    string GenerateRefreshToken();
    bool ValidateToken(string token);
    Guid? GetUserIdFromToken(string token);
}
