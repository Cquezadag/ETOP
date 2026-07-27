using ETOP.Domain.Common;

namespace ETOP.Domain.IAM.Entities;

public class Permission : Entity
{
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private Permission() { }

    public Permission(string name, string? description = null) : base()
    {
        Guard.NotNullOrEmpty(name, nameof(name));
        Name = name;
        Description = description;
    }
}
