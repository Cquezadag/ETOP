using System.Collections.Concurrent;
using System.Text;
using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class DeviceTelemetryPoller : BackgroundService, IDeviceTelemetryPoller
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceTelemetryPoller> _logger;

    private static readonly TimeSpan IdleInterval = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ActiveCallInterval = TimeSpan.FromSeconds(1);

    private readonly ConcurrentDictionary<Guid, DevicePollState> _deviceStates = new();

    public static readonly ConcurrentDictionary<Guid, byte> CommandsInProgress = new();

    public DeviceTelemetryPoller(
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceTelemetryPoller> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Device Telemetry Poller started. Idle: {Idle}s, Active call: {Active}s",
            IdleInterval.TotalSeconds, ActiveCallInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollDueDevicesAsync(stoppingToken);

                var nextDue = _deviceStates.Values
                    .Where(s => s.NextPollAt > DateTime.UtcNow)
                    .Select(s => s.NextPollAt)
                    .DefaultIfEmpty(DateTime.UtcNow.AddSeconds(5))
                    .Min();

                var delay = nextDue - DateTime.UtcNow;
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in telemetry poller");
                await Task.Delay(IdleInterval, stoppingToken);
            }
        }

        _logger.LogInformation("Device Telemetry Poller stopped");
    }

    private async Task PollDueDevicesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var adapterHost = scope.ServiceProvider.GetRequiredService<IAdapterHost>();
        var adapterRegistry = scope.ServiceProvider.GetRequiredService<IAdapterRegistry>();
        var telemetryRepo = scope.ServiceProvider.GetRequiredService<ITelemetryRepository>();

        var devices = await context.Set<Device>()
            .Where(d => d.Status != DeviceStatus.Decommissioned && 
                        !string.IsNullOrEmpty(d.AdapterId))
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var device in devices)
        {
            if (!_deviceStates.TryGetValue(device.Id, out var state))
            {
                state = new DevicePollState { NextPollAt = now };
                _deviceStates[device.Id] = state;
            }

            if (now < state.NextPollAt)
                continue;

            if (CommandsInProgress.ContainsKey(device.Id))
            {
                state.NextPollAt = now + TimeSpan.FromSeconds(2);
                continue;
            }

            try
            {
                var wasInCall = state.IsInCall;
                await PollDeviceAsync(device, state, adapterHost, adapterRegistry, telemetryRepo, context, cancellationToken);

                state.NextPollAt = now + (state.IsInCall ? ActiveCallInterval : IdleInterval);

                if (state.IsInCall != wasInCall)
                {
                    _logger.LogInformation(
                        "Device {DeviceName} call state changed: {OldState} -> {NewState}. Poll interval: {Interval}s",
                        device.DeviceName,
                        wasInCall ? "ACTIVE" : "IDLE",
                        state.IsInCall ? "ACTIVE" : "IDLE",
                        state.IsInCall ? ActiveCallInterval.TotalSeconds : IdleInterval.TotalSeconds);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to poll device {DeviceName}", device.DeviceName);
                state.NextPollAt = now + IdleInterval;
            }
        }

        var staleDeviceIds = _deviceStates.Keys
            .Where(id => !devices.Any(d => d.Id == id))
            .ToList();
        foreach (var id in staleDeviceIds)
            _deviceStates.TryRemove(id, out _);
    }

    private async Task PollDeviceAsync(
        Device device,
        DevicePollState state,
        IAdapterHost adapterHost,
        IAdapterRegistry adapterRegistry,
        ITelemetryRepository telemetryRepo,
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var adapterId = device.AdapterId!;
        var adapterInstance = await adapterHost.GetAdapterInstanceAsync(adapterId, cancellationToken);
        if (adapterInstance == null) return;

        var adapterRecord = await adapterRegistry.GetAdapterAsync(adapterId, cancellationToken);
        if (adapterRecord == null) return;

        var configuration = new AdapterConfiguration(
            adapterId,
            device.TenantId,
            adapterRecord.Configuration?.ProtocolEndpoint ?? string.Empty);

        var connection = await adapterInstance.ConnectAsync(configuration, cancellationToken);
        var timestamp = DateTime.UtcNow;
        var telemetryBatch = new List<TelemetryStream>();

        if (CommandsInProgress.ContainsKey(device.Id)) return;

        // CPAS - Phone Activity Status
        var cpasResponse = await SendCommand(connection, "CPAS", cancellationToken);
        int cpasValue = 0;
        if (cpasResponse != null && cpasResponse.Contains("OK"))
        {
            var data = ExtractData(cpasResponse);
            cpasValue = ParseCpasResponse(data);
            telemetryBatch.Add(new TelemetryStream(
                device.Id, "call-status", "phone-activity", cpasValue, "status", timestamp, 0, 4));
        }

        // CSQ - Signal Quality
        var csqResponse = await SendCommand(connection, "CSQ", cancellationToken);
        if (csqResponse != null && csqResponse.Contains("OK"))
        {
            var data = ExtractData(csqResponse);
            var csqParts = data.Split(':', StringSplitOptions.RemoveEmptyEntries);
            var valueStr = csqParts.Length > 1 ? csqParts[^1].Trim() : data.Trim();
            var parts = valueStr.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 &&
                int.TryParse(parts[0].Trim(), out int rssi) &&
                int.TryParse(parts[1].Trim(), out int ber))
            {
                bool wasInCall = state.IsInCall;
                state.IsInCall = rssi != 55; // User says 55 means idle, 31 means in call

                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "signal-quality", "rssi", rssi, "dBm", timestamp, 0, 60)); // increased max to 60 to fit 55
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "signal-quality", "ber", ber, "%", timestamp, 0, 7));
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "call-status", "call-active", state.IsInCall ? 1.0 : 0.0, "bool", timestamp, 0, 1));

                // Force hangup if IDLE
                if (!state.IsInCall)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var callService = scope.ServiceProvider.GetService<ETOP.Infrastructure.Recordings.IAsteriskCallService>();
                    if (callService != null)
                    {
                        bool isAsteriskStuck = callService.IsCallActive && callService.CallStartedAt.HasValue && (DateTime.UtcNow - callService.CallStartedAt.Value).TotalSeconds > 90;
                        if (wasInCall || isAsteriskStuck)
                        {
                            _logger.LogWarning("IsatDock reports IDLE (RSSI={Rssi}, wasInCall={WasInCall}, isStuck={IsStuck}). Forcing hangup to release FXO port.", rssi, wasInCall, isAsteriskStuck);
                            await callService.ForceHangupActiveCallAsync(cancellationToken);
                        }
                    }
                }
            }
        }

        // CREG - Network Registration (only in idle mode to reduce traffic)
        if (!state.IsInCall)
        {
            var cregResponse = await SendCommand(connection, "CREG", cancellationToken);
            if (cregResponse != null && cregResponse.Contains("OK"))
            {
                var data = ExtractData(cregResponse);
                var parts = data.Split(',', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), out int regStatus))
                {
                    telemetryBatch.Add(new TelemetryStream(
                        device.Id, "network-registration", "registration-status", regStatus, "status", timestamp, 0, 5));
                }
            }

            // CPIN - SIM Status (only in idle mode)
            var cpinResponse = await SendCommand(connection, "CPIN", cancellationToken);
            if (cpinResponse != null && cpinResponse.Contains("OK"))
            {
                var data = ExtractData(cpinResponse);
                var simReady = data.Contains("READY") ? 1.0 : 0.0;
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "sim-status", "sim-status", simReady, "status", timestamp, 0, 1));
            }
        }

        if (telemetryBatch.Count > 0)
        {
            await telemetryRepo.SaveBatchAsync(telemetryBatch, cancellationToken);

            device.MarkTelemetryReceived();
            await context.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Polled {DeviceName}: CPAS={Cpas} RSSI={Rssi} BER={Ber} Mode={Mode}",
                device.DeviceName,
                state.IsInCall ? "ACTIVE" : "IDLE",
                telemetryBatch.FirstOrDefault(t => t.MetricName == "rssi")?.Value,
                telemetryBatch.FirstOrDefault(t => t.MetricName == "ber")?.Value,
                state.IsInCall ? "FAST(1s)" : "SLOW(30s)");
        }
    }

    private static int ParseCpasResponse(string data)
    {
        var cleaned = data.Replace("+CPAS:", "").Trim();
        if (int.TryParse(cleaned, out var status))
            return status;
        return 0;
    }

    private static async Task<string?> SendCommand(IConnection connection, string command, CancellationToken cancellationToken)
    {
        var commandBytes = Encoding.UTF8.GetBytes(command);
        var responseBytes = await connection.SendAndReceiveAsync(commandBytes, cancellationToken: cancellationToken);
        return Encoding.UTF8.GetString(responseBytes);
    }

    private static string ExtractData(string response)
    {
        var lines = response.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var dataLines = lines.Where(l => !l.StartsWith("AT") && l != "OK" && l != "ERROR").ToList();
        return string.Join(",", dataLines);
    }

    private class DevicePollState
    {
        public DateTime NextPollAt { get; set; }
        public bool IsInCall { get; set; }
    }
}
