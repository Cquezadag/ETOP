using System.Collections.Concurrent;
using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Infrastructure.Recordings;
using ETOP.Infrastructure.Services.Telemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class CommandDispatcher : ICommandDispatcher
{
    private readonly IApplicationDbContext _context;
    private readonly IAdapterHost _adapterHost;
    private readonly IAdapterRegistry _adapterRegistry;
    private readonly IAdapterDiagnostics _diagnostics;
    private readonly IAsteriskCallService _callService;
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _inflightCommands = new();
    private readonly ILogger<CommandDispatcher> _logger;

    public CommandDispatcher(
        IApplicationDbContext context,
        IAdapterHost adapterHost,
        IAdapterRegistry adapterRegistry,
        IAdapterDiagnostics diagnostics,
        IAsteriskCallService callService,
        ILogger<CommandDispatcher> logger)
    {
        _context = context;
        _adapterHost = adapterHost;
        _adapterRegistry = adapterRegistry;
        _diagnostics = diagnostics;
        _callService = callService;
        _logger = logger;
    }

    public async Task<CommandResult> DispatchAsync(Command command, CancellationToken cancellationToken = default)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _inflightCommands.TryAdd(command.Id, cts);

        try
        {
            var device = await _context.Set<Device>()
                .FirstOrDefaultAsync(d => d.Id == command.DeviceId, cts.Token);

            var adapterId = device?.AdapterId ?? command.DeviceId.ToString();
            var adapterRecord = await _adapterRegistry.GetAdapterAsync(adapterId, cts.Token);

            if (adapterRecord == null)
                return CommandResult.Failed($"Adapter {adapterId} not found", "ADAPTER_NOT_FOUND");

            if (adapterRecord.Status == AdapterStatus.Disabled)
                return CommandResult.Failed("Adapter is disabled", "ADAPTER_DISABLED");

            if (adapterRecord.Status == AdapterStatus.Error)
                return CommandResult.Failed("Adapter is in error state", "ADAPTER_ERROR");

            if (!adapterRecord.Capabilities.SupportsCommandExecution)
                return CommandResult.Failed("Adapter does not support command execution", "UNSUPPORTED_COMMAND");

            var adapterInstance = await _adapterHost.GetAdapterInstanceAsync(adapterId, cts.Token);
            if (adapterInstance == null)
                return CommandResult.Failed($"Adapter {adapterId} is not running", "ADAPTER_NOT_RUNNING");

            var startTime = DateTime.UtcNow;

            DeviceTelemetryPoller.CommandsInProgress[command.DeviceId] = 1;
            try
            {
                _diagnostics.LogCommandDispatched(adapterId, command.Id, command.CommandType);
                var isVoiceCall = command.CommandType.Equals("ATD", StringComparison.OrdinalIgnoreCase);
                var isHangup = command.CommandType.Equals("ATH", StringComparison.OrdinalIgnoreCase);

                if (isHangup && _callService.IsCallActive && !string.IsNullOrEmpty(_callService.ActiveChannel))
                {
                    _logger.LogInformation("ATH via AMI Hangup: {Channel}", _callService.ActiveChannel);
                    var hangupOk = await _callService.HangupAsync(_callService.ActiveChannel, cts.Token);
                    var duration = DateTime.UtcNow - startTime;
                    if (hangupOk)
                    {
                        _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, true);
                        return CommandResult.Succeeded($"Hung up via Asterisk: {_callService.ActiveChannel}", duration);
                    }
                    else
                    {
                        _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, false);
                        return CommandResult.Failed("Hangup failed", "HANGUP_FAILED");
                    }
                }

                if (isVoiceCall)
                {
                    var phoneNumber = command.Parameters?.GetValueOrDefault("number")?.ToString() ?? "unknown";
                    var tenantId = command.TenantId;

                    _logger.LogInformation("ATD via AMI Originate: {Number} for device {DeviceId}", phoneNumber, command.DeviceId);
                    var callResult = await _callService.DialAsync(tenantId, command.DeviceId, phoneNumber, cts.Token);

                    var duration = DateTime.UtcNow - startTime;
                    if (callResult.Success)
                    {
                        _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, true);
                        var output = $"Call initiated via Asterisk.\nChannel: {callResult.Channel}\nRecording: {callResult.RecordingId ?? "none"}";
                        _logger.LogInformation("ATD Originate success: {Channel}", callResult.Channel);
                        return CommandResult.Succeeded(output, duration);
                    }
                    else
                    {
                        _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, false);
                        _logger.LogWarning("ATD Originate failed: {Error}", callResult.Error);
                        return CommandResult.Failed(callResult.Error ?? "Originate failed", "ORIGINATE_FAILED");
                    }
                }

                var configuration = new AdapterConfiguration(
                    adapterId,
                    command.TenantId,
                    adapterRecord.Configuration?.ProtocolEndpoint ?? string.Empty);

                var connection = await adapterInstance.ConnectAsync(configuration, cts.Token);

                var commandPayload = command.Parameters != null && command.Parameters.Count > 0
                    ? $"{command.CommandType} {string.Join(" ", command.Parameters.Select(p => p.Value))}"
                    : command.CommandType;
                var commandBytes = System.Text.Encoding.UTF8.GetBytes(commandPayload);
                var timeout = (TimeSpan?)null;
                var responseBytes = await connection.SendAndReceiveAsync(commandBytes, timeout, cts.Token);

                var duration2 = DateTime.UtcNow - startTime;
                var output2 = System.Text.Encoding.UTF8.GetString(responseBytes);

                _diagnostics.LogCommandCompleted(adapterId, command.Id, duration2, true);

                _logger.LogInformation("Command {CommandId} dispatched successfully in {Duration}ms",
                    command.Id, duration2.TotalMilliseconds);

                return CommandResult.Succeeded(output2, duration2);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Command {CommandId} was cancelled", command.Id);
                return CommandResult.Failed("Command was cancelled", "CANCELLED");
            }
            catch (TimeoutException)
            {
                var duration = DateTime.UtcNow - startTime;
                _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, false);
                return CommandResult.TimedOut(TimeSpan.FromSeconds(30));
            }
            catch (Exception ex)
            {
                var duration = DateTime.UtcNow - startTime;
                _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, false);
                _diagnostics.LogAdapterError(adapterId, ex.Message, ex);

                _logger.LogError(ex, "Failed to dispatch command {CommandId}", command.Id);

                return CommandResult.Failed(ex.Message);
            }
        }
        finally
        {
            DeviceTelemetryPoller.CommandsInProgress.TryRemove(command.DeviceId, out _);
            _inflightCommands.TryRemove(command.Id, out _);
            cts.Dispose();
        }
    }

    public async Task<IReadOnlyList<CommandResult>> DispatchBatchAsync(IReadOnlyList<Command> commands, CancellationToken cancellationToken = default)
    {
        var results = new List<CommandResult>();

        foreach (var command in commands)
        {
            var result = await DispatchAsync(command, cancellationToken);
            results.Add(result);
        }

        return results;
    }

    public Task CancelAsync(Guid commandId, CancellationToken cancellationToken = default)
    {
        if (_inflightCommands.TryGetValue(commandId, out var cts))
        {
            _logger.LogInformation("Cancelling command {CommandId}", commandId);
            cts.Cancel();
        }

        return Task.CompletedTask;
    }
}
