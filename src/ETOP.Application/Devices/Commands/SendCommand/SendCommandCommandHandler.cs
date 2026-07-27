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
        var devices = _context.Set<Device>();
        var device = await devices.FirstOrDefaultAsync(d => d.Id == request.DeviceId && d.TenantId == request.TenantId, cancellationToken);

        if (device == null)
            throw new InvalidOperationException($"Device {request.DeviceId} not found for tenant {request.TenantId}");

        if (device.Status != DeviceStatus.Online)
            throw new InvalidOperationException($"Device {request.DeviceId} is not online (status: {device.Status})");

        var command = new Command(
            request.TenantId,
            request.DeviceId,
            request.CommandType,
            request.Parameters);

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
