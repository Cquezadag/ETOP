using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class CommandSerializer : ICommandSerialization
{
    private readonly ConcurrentDictionary<Guid, CommandQueue> _deviceQueues = new();
    private readonly int _maxQueueSize = 10;
    private readonly ILogger<CommandSerializer> _logger;

    public CommandSerializer(ILogger<CommandSerializer> logger)
    {
        _logger = logger;
    }

    public Task<CommandQueueResult> EnqueueCommandAsync(Command command, CancellationToken cancellationToken = default)
    {
        var queue = _deviceQueues.GetOrAdd(command.DeviceId, _ => new CommandQueue());

        lock (queue.Lock)
        {
            if (queue.Commands.Count >= _maxQueueSize)
            {
                _logger.LogWarning("Command queue full for device {DeviceId}", command.DeviceId);
                return Task.FromResult(new CommandQueueResult
                {
                    Success = false,
                    CommandId = command.Id,
                    ErrorMessage = $"Command queue full for device {command.DeviceId}"
                });
            }

            queue.Commands.Enqueue(command);
            var position = queue.Commands.Count;

            _logger.LogDebug("Enqueued command {CommandId} for device {DeviceId} at position {Position}",
                command.Id, command.DeviceId, position);

            return Task.FromResult(new CommandQueueResult
            {
                Success = true,
                CommandId = command.Id,
                QueuePosition = position
            });
        }
    }

    public Task<Command?> DequeueCommandAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        if (!_deviceQueues.TryGetValue(deviceId, out var queue))
        {
            return Task.FromResult<Command?>(null);
        }

        lock (queue.Lock)
        {
            if (queue.Commands.TryDequeue(out var command))
            {
                _logger.LogDebug("Dequeued command {CommandId} for device {DeviceId}",
                    command.Id, deviceId);
                return Task.FromResult<Command?>(command);
            }
        }

        return Task.FromResult<Command?>(null);
    }

    public Task<bool> CancelCommandAsync(Guid commandId, CancellationToken cancellationToken = default)
    {
        foreach (var queue in _deviceQueues.Values)
        {
            lock (queue.Lock)
            {
                var remaining = new Queue<Command>();
                var found = false;

                while (queue.Commands.Count > 0)
                {
                    var cmd = queue.Commands.Dequeue();
                    if (cmd.Id == commandId)
                    {
                        found = true;
                        _logger.LogInformation("Cancelled command {CommandId}", commandId);
                    }
                    else
                    {
                        remaining.Enqueue(cmd);
                    }
                }

                while (remaining.Count > 0)
                {
                    queue.Commands.Enqueue(remaining.Dequeue());
                }

                if (found)
                {
                    return Task.FromResult(true);
                }
            }
        }

        return Task.FromResult(false);
    }

    public Task<CommandQueueStatus> GetQueueStatusAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        if (!_deviceQueues.TryGetValue(deviceId, out var queue))
        {
            return Task.FromResult(new CommandQueueStatus
            {
                DeviceId = deviceId,
                PendingCommands = 0,
                IsProcessing = false
            });
        }

        lock (queue.Lock)
        {
            return Task.FromResult(new CommandQueueStatus
            {
                DeviceId = deviceId,
                PendingCommands = queue.Commands.Count,
                IsProcessing = queue.IsProcessing,
                LastCommandAt = queue.LastCommandAt
            });
        }
    }

    public Task<int> GetTotalQueuedCommandsAsync(CancellationToken cancellationToken = default)
    {
        var total = _deviceQueues.Values.Sum(q =>
        {
            lock (q.Lock)
            {
                return q.Commands.Count;
            }
        });

        return Task.FromResult(total);
    }

    private class CommandQueue
    {
        public Queue<Command> Commands { get; } = new();
        public object Lock { get; } = new();
        public bool IsProcessing { get; set; }
        public DateTime? LastCommandAt { get; set; }
    }
}
