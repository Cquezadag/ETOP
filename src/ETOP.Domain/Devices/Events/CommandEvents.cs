using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.Events;

public class CommandQueuedEvent : DomainEvent
{
    public override string EventType => "CommandQueued";
    public Guid CommandId { get; }
    public Guid DeviceId { get; }
    public string CommandType { get; }
    public int QueuePosition { get; }

    public CommandQueuedEvent(Guid commandId, Guid deviceId, string commandType, int queuePosition)
    {
        CommandId = commandId;
        DeviceId = deviceId;
        CommandType = commandType;
        QueuePosition = queuePosition;
    }
}

public class CommandDispatchedEvent : DomainEvent
{
    public override string EventType => "CommandDispatched";
    public Guid CommandId { get; }
    public Guid DeviceId { get; }
    public string CommandType { get; }

    public CommandDispatchedEvent(Guid commandId, Guid deviceId, string commandType)
    {
        CommandId = commandId;
        DeviceId = deviceId;
        CommandType = commandType;
    }
}

public class CommandCompletedEvent : DomainEvent
{
    public override string EventType => "CommandCompleted";
    public Guid CommandId { get; }
    public Guid DeviceId { get; }
    public string CommandType { get; }
    public bool Success { get; }

    public CommandCompletedEvent(Guid commandId, Guid deviceId, string commandType, bool success)
    {
        CommandId = commandId;
        DeviceId = deviceId;
        CommandType = commandType;
        Success = success;
    }
}

public class CommandFailedEvent : DomainEvent
{
    public override string EventType => "CommandFailed";
    public Guid CommandId { get; }
    public Guid DeviceId { get; }
    public string CommandType { get; }
    public string Error { get; }
    public string? ErrorCode { get; }

    public CommandFailedEvent(Guid commandId, Guid deviceId, string commandType, string error, string? errorCode = null)
    {
        CommandId = commandId;
        DeviceId = deviceId;
        CommandType = commandType;
        Error = error;
        ErrorCode = errorCode;
    }
}

public class CommandTimedOutEvent : DomainEvent
{
    public override string EventType => "CommandTimedOut";
    public Guid CommandId { get; }
    public Guid DeviceId { get; }
    public string CommandType { get; }
    public TimeSpan Timeout { get; }

    public CommandTimedOutEvent(Guid commandId, Guid deviceId, string commandType, TimeSpan timeout)
    {
        CommandId = commandId;
        DeviceId = deviceId;
        CommandType = commandType;
        Timeout = timeout;
    }
}

public class CommandCancelledEvent : DomainEvent
{
    public override string EventType => "CommandCancelled";
    public Guid CommandId { get; }
    public Guid DeviceId { get; }
    public string CommandType { get; }

    public CommandCancelledEvent(Guid commandId, Guid deviceId, string commandType)
    {
        CommandId = commandId;
        DeviceId = deviceId;
        CommandType = commandType;
    }
}
