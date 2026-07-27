using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface ICommandDispatcher
{
    Task<CommandResult> DispatchAsync(Command command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommandResult>> DispatchBatchAsync(IReadOnlyList<Command> commands, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid commandId, CancellationToken cancellationToken = default);
}
