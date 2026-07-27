using ETOP.Domain.Common;

namespace ETOP.Domain.IAM.Events;

public class UserRoleChanged : DomainEvent
{
    public override string EventType => "UserRoleChanged";
    public Guid UserId { get; }
    public string RoleName { get; }
    public bool IsAdded { get; }

    public UserRoleChanged(Guid userId, string roleName, bool isAdded)
    {
        UserId = userId;
        RoleName = roleName;
        IsAdded = isAdded;
    }
}
