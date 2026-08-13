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

                if (isHangup)
                {
                    _logger.LogInformation("Deteniendo llamada en Asterisk para el canal activo (o forzando limpieza)");
                    
                    try 
                    {
                        await _callService.ForceHangupActiveCallAsync(cts.Token);
                        _logger.LogInformation("Asterisk hangup executed. Continuing to send ATH to device via USB to ensure satellite drop.");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Asterisk force hangup failed, continuing to send ATH via USB");
                    }
                    
                    // Retry ATH up to 3 times with delay to ensure satellite link releases
                    for (int attempt = 1; attempt <= 3; attempt++)
                    {
                        _logger.LogInformation("ATH attempt {Attempt}/3 to device via USB", attempt);
                        try
                        {
                            // Small delay before ATH to let device settle
                            await Task.Delay(500, cts.Token);
                            
                            // Send ATH directly via adapter (bypass normal command flow)
                            var athAdapter = adapterInstance;
                            var athConfig = new AdapterConfiguration(
                                adapterId,
                                command.TenantId,
                                adapterRecord.Configuration?.ProtocolEndpoint ?? string.Empty);
                            var athConnection = await athAdapter.ConnectAsync(athConfig, cts.Token);
                            var athBytes = System.Text.Encoding.UTF8.GetBytes("ATH");
                            var athResponse = await athConnection.SendAndReceiveAsync(athBytes, TimeSpan.FromSeconds(5), cts.Token);
                            var athResponseStr = System.Text.Encoding.UTF8.GetString(athResponse);
                            _logger.LogInformation("ATH attempt {Attempt} response: {Response}", attempt, athResponseStr.Trim());
                            
                            if (athResponseStr.Contains("OK"))
                            {
                                _logger.LogInformation("ATH successful on attempt {Attempt}", attempt);
                                break;
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "ATH attempt {Attempt} failed", attempt);
                        }
                    }
                    
                    // Additional delay after ATH to ensure satellite link fully releases
                    _logger.LogInformation("Post-ATH delay: waiting 5s for satellite link release");
                    await Task.Delay(5000, cts.Token);
                }

                if (isVoiceCall)
                {
                    var phoneNumber = command.Parameters?.GetValueOrDefault("number")?.ToString() ?? "unknown";
                    var tenantId = command.TenantId;

                    // Pre-dial cooldown guard
                    if (_callService.IsInCooldown)
                    {
                        var remaining = _callService.CooldownRemaining;
                        _logger.LogWarning("Call cooldown active, {Remaining:F1}s remaining. Rejecting dial to {Number}.", remaining, phoneNumber);
                        return CommandResult.Failed($"Call cooldown active, {remaining:F0}s remaining", "COOLDOWN_ACTIVE");
                    }

                    _logger.LogInformation("Iniciando grabación y marcación en Asterisk para llamada a {Number} en {DeviceId}", phoneNumber, command.DeviceId);
                    
                    try
                    {
                        var callResult = await _callService.DialAsync(tenantId, command.DeviceId, phoneNumber, cts.Token);
                        if (callResult.Success)
                        {
                            _logger.LogInformation("Asterisk call initiated successfully. Call is handled by Asterisk/ADDPAC. NOT sending ATD to device via USB to avoid double-dial.");
                            _diagnostics.LogCommandCompleted(adapterId, command.Id, DateTime.UtcNow - startTime, true);
                            return CommandResult.Succeeded($"Call initiated via Asterisk. Recording ID: {callResult.RecordingId}", DateTime.UtcNow - startTime);
                        }
                        else
                        {
                            _logger.LogWarning("Asterisk call failed: {Error}. Falling back to ATD via USB.", callResult.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Exception during Asterisk DialAsync. Falling back to ATD via USB.");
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

                // Map logical command types to actual AT commands for IsatDock (Qualcomm/Quectel chipset)
                var atMapping = commandPayload.ToUpperInvariant() switch
                {
                    "GET_GPS" => "AT+QGPSLOC=2",
                    "GET_RSSI" => "AT+CSQ",
                    "GET_STATUS" => "AT+CPAS",
                    "GPS_ON" => "AT+QGPS=1",
                    "GPS_OFF" => "AT+QGPS=0",
                    _ => commandPayload
                };
                var finalPayload = atMapping;

                // For GET_GPS, enable GNSS first if needed
                if (command.CommandType.Equals("GET_GPS", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("Enabling GNSS via AT+QGPS=1 before position request for {DeviceId}", command.DeviceId);
                    var enableBytes = System.Text.Encoding.UTF8.GetBytes("AT+QGPS=1");
                    try
                    {
                        var enableResp = await connection.SendAndReceiveAsync(enableBytes, null, cts.Token);
                        var enableRespStr = System.Text.Encoding.UTF8.GetString(enableResp);
                        _logger.LogInformation("AT+QGPS=1 response: {Response}", enableRespStr.Trim());
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to enable GNSS, continuing with position request");
                    }
                }
                var commandBytes = System.Text.Encoding.UTF8.GetBytes(finalPayload);
                var timeout = isVoiceCall ? TimeSpan.FromSeconds(30) : (TimeSpan?)null;
                var responseBytes = await connection.SendAndReceiveAsync(commandBytes, timeout, cts.Token);

                var duration2 = DateTime.UtcNow - startTime;
                var output2 = System.Text.Encoding.UTF8.GetString(responseBytes);

                _diagnostics.LogCommandCompleted(adapterId, command.Id, duration2, true);

                _logger.LogInformation("Command {CommandId} dispatched successfully in {Duration}ms. Response: {Response}",
                    command.Id, duration2.TotalMilliseconds, output2.Trim());

                // After ATH, wait for satellite link to release before allowing new calls
                if (isHangup)
                {
                    var releaseDelay = TimeSpan.FromSeconds(3);
                    _logger.LogInformation("Post-ATH cooldown: waiting {Delay}s for satellite link release", releaseDelay.TotalSeconds);
                    await Task.Delay(releaseDelay, cts.Token);

                    // Verify device is idle by polling CPAS
                    try
                    {
                        var cpasBytes = System.Text.Encoding.UTF8.GetBytes("AT+CPAS");
                        var cpasResp = await connection.SendAndReceiveAsync(cpasBytes, TimeSpan.FromSeconds(5), cts.Token);
                        var cpasStr = System.Text.Encoding.UTF8.GetString(cpasResp).Trim();
                        _logger.LogInformation("Post-ATH CPAS check: {Response}", cpasStr);

                        if (cpasStr.Contains("0"))
                        {
                            _logger.LogInformation("Satellite link confirmed released (device idle)");
                        }
                        else
                        {
                            _logger.LogWarning("Device still busy after post-ATH delay: {Response}", cpasStr);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to verify device idle state after ATH");
                    }
                }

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
