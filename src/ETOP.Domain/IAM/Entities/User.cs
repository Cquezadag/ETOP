using ETOP.Domain.Common;
using ETOP.Domain.IAM.Enums;
using ETOP.Domain.IAM.Events;
using ETOP.Domain.IAM.ValueObjects;

namespace ETOP.Domain.IAM.Entities;

public class User : AggregateRoot
{
    public Email Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = string.Empty;
    public PasswordHash PasswordHash { get; private set; } = null!;
    public UserStatus Status { get; private set; }
    public bool MfaEnabled { get; private set; }
    public DateTime? LastLoginAt { get; private set; }

    public string Theme { get; private set; } = "system";
    public string Language { get; private set; } = "en";

    private readonly List<Role> _roles = new();
    public IReadOnlyCollection<Role> Roles => _roles.AsReadOnly();

    private User() { }

    public User(Email email, string displayName, PasswordHash passwordHash) : base()
    {
        Guard.NotNull(email, nameof(email));
        Guard.NotNullOrEmpty(displayName, nameof(displayName));
        Guard.NotNull(passwordHash, nameof(passwordHash));

        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        Status = UserStatus.PendingActivation;
        MfaEnabled = false;

        AddDomainEvent(new UserRegistered(Id, email.Value));
    }

    public void Activate()
    {
        Status = UserStatus.Active;
    }

    public void Deactivate()
    {
        Status = UserStatus.Inactive;
    }

    public void Suspend()
    {
        Status = UserStatus.Suspended;
    }

    public void AddRole(Role role)
    {
        Guard.NotNull(role, nameof(role));
        if (!_roles.Contains(role))
        {
            _roles.Add(role);
            AddDomainEvent(new UserRoleChanged(Id, role.Name, true));
        }
    }

    public void RemoveRole(Role role)
    {
        if (_roles.Remove(role))
        {
            AddDomainEvent(new UserRoleChanged(Id, role.Name, false));
        }
    }

    public bool HasRole(string roleName)
    {
        return _roles.Any(r => r.Name == roleName);
    }

    public bool HasPermission(string permissionName)
    {
        return _roles.Any(r => r.HasPermission(permissionName));
    }

    public void UpdatePassword(PasswordHash newPasswordHash)
    {
        Guard.NotNull(newPasswordHash, nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
    }

    public void RecordLogin()
    {
        LastLoginAt = DateTime.UtcNow;
    }

    public void UpdatePreferences(string theme, string language)
    {
        Theme = theme ?? "system";
        Language = language ?? "en";
    }
}
