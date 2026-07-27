using ETOP.Domain.Common;

namespace ETOP.Domain.IAM.Entities;

public class Role : Entity
{
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    private readonly List<Permission> _permissions = new();
    public IReadOnlyCollection<Permission> Permissions => _permissions.AsReadOnly();

    private Role() { }

    public Role(string name, string? description = null) : base()
    {
        Guard.NotNullOrEmpty(name, nameof(name));
        Name = name;
        Description = description;
    }

    public void AddPermission(Permission permission)
    {
        Guard.NotNull(permission, nameof(permission));
        if (!_permissions.Contains(permission))
            _permissions.Add(permission);
    }

    public void RemovePermission(Permission permission)
    {
        _permissions.Remove(permission);
    }

    public bool HasPermission(string permissionName)
    {
        return _permissions.Any(p => p.Name == permissionName);
    }
}
