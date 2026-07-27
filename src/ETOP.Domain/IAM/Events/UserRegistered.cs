using ETOP.Domain.Common;

namespace ETOP.Domain.IAM.Events;

public class UserRegistered : DomainEvent
{
    public override string EventType => "UserRegistered";
    public Guid UserId { get; }
    public string Email { get; }

    public UserRegistered(Guid userId, string email)
    {
        UserId = userId;
        Email = email;
    }
}
