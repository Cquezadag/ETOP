using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Commands.SendCommand;

public class SendCommandCommandHandler : IRequestHandler<SendCommandCommand, SendCommandResult>
{
    private readonly IApplicationDbContext _context;
    private readonly ICommandDispatcher _commandDispatcher;

    public SendCommandCommandHandler(IApplicationDbContext context, ICommandDispatcher commandDispatcher)
    {
        _context = context;
        _commandDispatcher = commandDispatcher;
    }

    public async Task<SendCommandResult> Handle(SendCommandCommand request, CancellationToken cancellationToken)
    {
        var query = _context.Set<Device>().AsQueryable();
        if (request.TenantId.HasValue)
        {
            query = query.Where(d => d.TenantId == request.TenantId.Value);
        }

        var device = await query.FirstOrDefaultAsync(d => d.Id == request.DeviceId, cancellationToken);

        if (device == null)
            throw new InvalidOperationException($"Device {request.DeviceId} not found" + (request.TenantId.HasValue ? $" for tenant {request.TenantId}" : ""));

        if (device.Status != DeviceStatus.Online)
            throw new InvalidOperationException($"Device {request.DeviceId} is not online (status: {device.Status})");

        var command = new Command(
            device.TenantId,
            request.DeviceId,
            request.CommandType,
            request.Parameters);

        command.CallerInfo = request.CallerInfo;
        command.Dispatch();

        var commands = _context.Set<Command>();
        commands.Add(command);
        await _context.SaveChangesAsync(cancellationToken);

        var result = await _commandDispatcher.DispatchAsync(command, cancellationToken);

        if (result.Success)
            command.Complete(result.Output);
        else if (result.ErrorCode == "TIMEOUT")
            command.Timeout();
        else
            command.Fail(result.Error ?? "Unknown error", result.ErrorCode);

        await _context.SaveChangesAsync(cancellationToken);

        return new SendCommandResult
        {
            CommandId = command.Id,
            Success = result.Success,
            Output = result.Output,
            Error = result.Error,
            ErrorCode = result.ErrorCode,
            Duration = result.Duration
        };
    }
}
