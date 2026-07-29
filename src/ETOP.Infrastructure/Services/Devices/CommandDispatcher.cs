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
    private readonly ICallRecordingService _recordingService;
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _inflightCommands = new();
    private readonly ILogger<CommandDispatcher> _logger;

    public CommandDispatcher(
        IApplicationDbContext context,
        IAdapterHost adapterHost,
        IAdapterRegistry adapterRegistry,
        IAdapterDiagnostics diagnostics,
        ICallRecordingService recordingService,
        ILogger<CommandDispatcher> logger)
    {
        _context = context;
        _adapterHost = adapterHost;
        _adapterRegistry = adapterRegistry;
        _diagnostics = diagnostics;
        _recordingService = recordingService;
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

                var configuration = new AdapterConfiguration(
                    adapterId,
                    command.TenantId,
                    adapterRecord.Configuration?.ProtocolEndpoint ?? string.Empty);

                var connection = await adapterInstance.ConnectAsync(configuration, cts.Token);

                var commandPayload = command.Parameters != null && command.Parameters.Count > 0
                    ? $"{command.CommandType} {string.Join(" ", command.Parameters.Select(p => p.Value))}"
                    : command.CommandType;
                var commandBytes = System.Text.Encoding.UTF8.GetBytes(commandPayload);
                var isVoiceCall = command.CommandType.Equals("ATD", StringComparison.OrdinalIgnoreCase);
                var timeout = isVoiceCall ? TimeSpan.FromSeconds(30) : (TimeSpan?)null;
                var responseBytes = await connection.SendAndReceiveAsync(commandBytes, timeout, cts.Token);

                var duration = DateTime.UtcNow - startTime;
                var output = System.Text.Encoding.UTF8.GetString(responseBytes);

                _diagnostics.LogCommandCompleted(adapterId, command.Id, duration, true);

                _logger.LogInformation("Command {CommandId} dispatched successfully in {Duration}ms",
                    command.Id, duration.TotalMilliseconds);

                if (isVoiceCall)
                {
                    var phoneNumber = command.Parameters?.GetValueOrDefault("number")?.ToString() ?? "unknown";
                    var tenantId = command.TenantId;
                    var asteriskChannel = $"SIP/inmarsat-{phoneNumber}";
                    var asteriskUniqueId = command.Id.ToString();
                    try
                    {
                        var recording = await _recordingService.StartRecordingAsync(
                            tenantId, command.DeviceId, phoneNumber,
                            asteriskChannel, asteriskUniqueId, cts.Token);
                        if (recording != null)
                            _logger.LogInformation("AMI Monitor started for command {CommandId} on {Channel}", command.Id, asteriskChannel);
                    }
                    catch (Exception recEx)
                    {
                        _logger.LogWarning(recEx, "Failed to start AMI recording for command {CommandId}", command.Id);
                    }
                }

                return CommandResult.Succeeded(output, duration);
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
