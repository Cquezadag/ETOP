using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface ICommandSerialization
{
    Task<CommandQueueResult> EnqueueCommandAsync(Command command, CancellationToken cancellationToken = default);
    Task<Command?> DequeueCommandAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<bool> CancelCommandAsync(Guid commandId, CancellationToken cancellationToken = default);
    Task<CommandQueueStatus> GetQueueStatusAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<int> GetTotalQueuedCommandsAsync(CancellationToken cancellationToken = default);
}

public record CommandQueueResult
{
    public bool Success { get; init; }
    public Guid CommandId { get; init; }
    public int QueuePosition { get; init; }
    public string? ErrorMessage { get; init; }
}

public record CommandQueueStatus
{
    public Guid DeviceId { get; init; }
    public int PendingCommands { get; init; }
    public bool IsProcessing { get; init; }
    public DateTime? LastCommandAt { get; init; }
}
