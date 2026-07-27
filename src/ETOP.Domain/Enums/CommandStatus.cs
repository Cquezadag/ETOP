namespace ETOP.Domain.Enums;

public enum CommandStatus
{
    Pending = 0,
    Queued = 1,
    Dispatched = 2,
    InProgress = 3,
    Completed = 4,
    Failed = 5,
    TimedOut = 6,
    Cancelled = 7
}
