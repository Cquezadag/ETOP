using ETOP.Domain.Common;
using ETOP.Domain.Enums;
using ETOP.Domain.Devices.Events;

namespace ETOP.Domain.Devices.Entities;

public class Command : AggregateRoot
{
    public Guid TenantId { get; }
    public string CommandType { get; } = string.Empty;
    public Guid DeviceId { get; }
    public IReadOnlyDictionary<string, object> Parameters { get; } = new Dictionary<string, object>();
    public CommandStatus Status { get; private set; } = CommandStatus.Pending;
    public DateTime SentAt { get; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? ResultOutput { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? ErrorCode { get; private set; }
    public TimeSpan? ExecutionTime { get; private set; }
    public string? CallerInfo { get; set; }

    private Command() { }

    public Command(
        Guid tenantId,
        Guid deviceId,
        string commandType,
        IReadOnlyDictionary<string, object>? parameters = null,
        DateTime sentAt = default)
    {
        TenantId = tenantId;
        DeviceId = deviceId;
        CommandType = commandType;
        Parameters = parameters ?? new Dictionary<string, object>();
        SentAt = sentAt == default ? DateTime.UtcNow : sentAt;
    }

    public void Queue(int queuePosition)
    {
        Status = CommandStatus.Queued;
        AddDomainEvent(new CommandQueuedEvent(Id, DeviceId, CommandType, queuePosition));
    }

    public void Dispatch()
    {
        Status = CommandStatus.Dispatched;
        StartedAt = DateTime.UtcNow;

        AddDomainEvent(new CommandDispatchedEvent(Id, DeviceId, CommandType));
    }

    public void Start()
    {
        Status = CommandStatus.InProgress;
        StartedAt ??= DateTime.UtcNow;
    }

    public void Complete(string output, IReadOnlyDictionary<string, object>? metadata = null)
    {
        ResultOutput = output;
        Status = CommandStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        ExecutionTime = StartedAt.HasValue ? CompletedAt.Value - StartedAt.Value : null;

        AddDomainEvent(new CommandCompletedEvent(Id, DeviceId, CommandType, true));
    }

    public void Fail(string error, string? errorCode = null)
    {
        ErrorMessage = error;
        ErrorCode = errorCode;
        Status = CommandStatus.Failed;
        CompletedAt = DateTime.UtcNow;
        ExecutionTime = StartedAt.HasValue ? CompletedAt.Value - StartedAt.Value : null;

        AddDomainEvent(new CommandFailedEvent(Id, DeviceId, CommandType, error, errorCode));
    }

    public void Timeout()
    {
        ErrorMessage = $"Command timed out after {ExecutionTime?.TotalSeconds ?? 30}s";
        ErrorCode = "TIMEOUT";
        Status = CommandStatus.TimedOut;
        CompletedAt = DateTime.UtcNow;
        ExecutionTime = StartedAt.HasValue ? CompletedAt.Value - StartedAt.Value : null;

        AddDomainEvent(new CommandTimedOutEvent(Id, DeviceId, CommandType, ExecutionTime ?? TimeSpan.Zero));
    }

    public void Cancel()
    {
        Status = CommandStatus.Cancelled;
        CompletedAt = DateTime.UtcNow;
        AddDomainEvent(new CommandCancelledEvent(Id, DeviceId, CommandType));
    }
}
