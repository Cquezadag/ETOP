using ETOP.Domain.IAM.Enums;

namespace ETOP.Application.IAM.DTOs;

public class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public UserStatus Status { get; set; }
    public bool MfaEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string Theme { get; set; } = "system";
    public string Language { get; set; } = "en";
    public List<RoleDto> Roles { get; set; } = new();
}
