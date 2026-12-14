using System.Collections.Concurrent;
using System.Text;
using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Domain.Enums;
using ETOP.Infrastructure.Recordings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class DeviceTelemetryPoller : BackgroundService, IDeviceTelemetryPoller
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceTelemetryPoller> _logger;

    // Default polling intervals (used when no DB config exists)
    private static readonly TimeSpan IdlePollInterval = TimeSpan.FromSeconds(900);
    private static readonly TimeSpan ActiveCallPollInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan CsqIdleInterval = TimeSpan.FromSeconds(900);
    private static readonly TimeSpan CsqActiveInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan CregInterval = TimeSpan.FromSeconds(1800);
    private static readonly TimeSpan CpinInterval = TimeSpan.FromSeconds(3600);
    private static readonly TimeSpan DeviceInfoInterval = TimeSpan.FromSeconds(3600);

    private readonly ConcurrentDictionary<Guid, DevicePollState> _deviceStates = new();
    private PollingConfig? _cachedConfig;
    private DateTime _configLastLoaded = DateTime.MinValue;

    public static readonly ConcurrentDictionary<Guid, byte> CommandsInProgress = new();

    private async Task<PollingConfig> GetPollingConfigAsync(IApplicationDbContext context, CancellationToken ct)
    {
        // Cache config for 5 minutes
        if (_cachedConfig != null && (DateTime.UtcNow - _configLastLoaded).TotalMinutes < 5)
            return _cachedConfig;

        try
        {
            _cachedConfig = await context.Set<PollingConfig>().FirstOrDefaultAsync(ct)
                ?? new PollingConfig(); // Use defaults if no config exists
            _configLastLoaded = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load polling config, using defaults");
            _cachedConfig = new PollingConfig();
        }
        return _cachedConfig;
    }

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
            "Device Telemetry Poller started. Idle: {Idle}s, Active call: {Active}s, CSQ idle: {CsqIdle}s, CSQ active: {CsqActive}s",
            IdlePollInterval.TotalSeconds, ActiveCallPollInterval.TotalSeconds,
            CsqIdleInterval.TotalSeconds, CsqActiveInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollDueDevicesAsync(stoppingToken);

                // Check if there's an active call - if so, poll again in 5 seconds
                using var scope = _scopeFactory.CreateScope();
                var callService = scope.ServiceProvider.GetService<ETOP.Infrastructure.Recordings.IAsteriskCallService>();
                var hasActiveCall = callService?.IsCallActive == true;

                var nextDue = _deviceStates.Values
                    .Where(s => s.NextPollAt > DateTime.UtcNow)
                    .Select(s => s.NextPollAt)
                    .DefaultIfEmpty(DateTime.UtcNow.AddSeconds(5))
                    .Min();

                // If there's an active call, override to poll in 5 seconds
                if (hasActiveCall)
                    nextDue = DateTime.UtcNow.AddSeconds(ActiveCallPollInterval.TotalSeconds);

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
                await Task.Delay(IdlePollInterval, stoppingToken);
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
                state.NextPollAt = now + TimeSpan.FromSeconds(5);
                continue;
            }

            try
            {
                var wasInCall = state.IsInCall;
                await PollDeviceAsync(device, state, adapterHost, adapterRegistry, telemetryRepo, context, cancellationToken);

                state.NextPollAt = now + (state.IsInCall ? ActiveCallPollInterval : IdlePollInterval);
                state.ConsecutiveFailures = 0;

                if (state.IsInCall != wasInCall)
                {
                    _logger.LogInformation(
                        "Device {DeviceName} call state changed: {OldState} -> {NewState}. Poll interval: {Interval}s, CSQ interval: {CsqInterval}s",
                        device.DeviceName,
                        wasInCall ? "ACTIVE" : "IDLE",
                        state.IsInCall ? "ACTIVE" : "IDLE",
                        state.IsInCall ? ActiveCallPollInterval.TotalSeconds : IdlePollInterval.TotalSeconds,
                        state.IsInCall ? CsqActiveInterval.TotalSeconds : CsqIdleInterval.TotalSeconds);
                }
            }
            catch (Exception ex)
            {
                state.ConsecutiveFailures++;
                var backoff = ComputeFailureBackoff(state.ConsecutiveFailures);
                state.NextPollAt = now + backoff;

                _logger.LogWarning(ex,
                    "Failed to poll device {DeviceName} (failure {Failures}, next retry in {Backoff}s)",
                    device.DeviceName, state.ConsecutiveFailures, backoff.TotalSeconds);

                // Connection/IO errors (stuck COM port, USB unplug) require a full
                // adapter reconnect — the open SerialPort stays broken otherwise.
                if (IsConnectionFailure(ex))
                {
                    await TryForceReconnectAsync(device, adapterHost, cancellationToken);
                    state.NextPollAt = DateTime.UtcNow + TimeSpan.FromSeconds(Math.Min(backoff.TotalSeconds, 30));
                }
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
        var config = await GetPollingConfigAsync(context, cancellationToken);
        var idleInterval = TimeSpan.FromSeconds(config.IdlePollSeconds);
        var activeInterval = TimeSpan.FromSeconds(config.ActiveCallPollSeconds);
        var csqIdle = TimeSpan.FromSeconds(config.CsqIdleSeconds);
        var csqActive = TimeSpan.FromSeconds(config.CsqActiveSeconds);
        var cregInterval = TimeSpan.FromSeconds(config.CregSeconds);
        var cpinInterval = TimeSpan.FromSeconds(config.CpinSeconds);
        var deviceInfoInterval = TimeSpan.FromSeconds(config.DeviceInfoSeconds);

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

        // CPAS - Phone Activity Status (always send, low battery impact)
        var cpasResponse = await SendCommand(connection, "CPAS", cancellationToken);
        int cpasValue = 0;
        if (cpasResponse != null && cpasResponse.Contains("OK"))
        {
            var data = ExtractData(cpasResponse);
            cpasValue = ParseCpasResponse(data);
            telemetryBatch.Add(new TelemetryStream(
                device.Id, "call-status", "phone-activity", cpasValue, "status", timestamp, 0, 4));
        }

        // Determine call state from Asterisk (not IsatDock RSSI which never changes
        // during satellite calls through the ADDPAC SIP trunk).
        using var callScope = _scopeFactory.CreateScope();
        var callService = callScope.ServiceProvider.GetService<ETOP.Infrastructure.Recordings.IAsteriskCallService>();
        if (callService != null)
        {
            // Network Error / Call Drop Detection
            // If Asterisk thinks we are in a call, but the phone says it's Ready (0),
            // and the call started more than 30 seconds ago (to allow for dialing time),
            // it means the network call dropped or failed to connect!
            //
            // IMPORTANT: IsatDock sometimes reports CPAS=0 temporarily during satellite calls
            // due to link renegotiation. We use 30s threshold and require consecutive CPAS=0
            // readings before forcing hangup to avoid false positives.
            if (callService.IsCallActive && cpasValue == 0 && 
                callService.CallStartedAt.HasValue && 
                (DateTime.UtcNow - callService.CallStartedAt.Value).TotalSeconds > 30)
            {
                state.CpasZeroCount++;
                if (state.CpasZeroCount >= 3)
                {
                    _logger.LogWarning("Call network error or drop detected! CPAS is 0 for {Count} consecutive polls but Asterisk is active. Forcing hangup.", state.CpasZeroCount);
                    await callService.ForceHangupActiveCallAsync(cancellationToken);
                    state.CpasZeroCount = 0;
                }
                else
                {
                    _logger.LogDebug("CPAS is 0 but waiting for consecutive readings before forcing hangup (count={Count})", state.CpasZeroCount);
                }
            }
            else if (cpasValue != 0)
            {
                // Reset counter if CPAS is not 0
                state.CpasZeroCount = 0;
            }

            state.IsInCall = callService.IsCallActive;

            // Reset CPAS zero counter when call ends
            if (!callService.IsCallActive && state.CpasZeroCount > 0)
            {
                state.CpasZeroCount = 0;
            }

            telemetryBatch.Add(new TelemetryStream(
                device.Id, "call-status", "call-active", state.IsInCall ? 1.0 : 0.0, "bool", timestamp, 0, 1));
        }

        // CSQ - Signal Quality (adaptive interval: 10s during call, 5min idle)
        // CSQ triggers satellite RF measurement - biggest battery drainer
        var csqDue = state.IsInCall
            ? state.LastCsqAt + csqActive
            : state.LastCsqAt + csqIdle;
        if (timestamp >= csqDue)
        {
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
                    telemetryBatch.Add(new TelemetryStream(
                        device.Id, "signal-quality", "rssi", rssi, "dBm", timestamp, 0, 60));
                    telemetryBatch.Add(new TelemetryStream(
                        device.Id, "signal-quality", "ber", ber, "%", timestamp, 0, 7));
                }
            }
            state.LastCsqAt = timestamp;
        }

        // CREG - Network Registration (only in idle mode, every 15 min)
        if (!state.IsInCall && timestamp >= state.LastCregAt + cregInterval)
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
            state.LastCregAt = timestamp;
        }

        // CPIN - SIM Status (only in idle mode, every 30 min)
        if (!state.IsInCall && timestamp >= state.LastCpinAt + cpinInterval)
        {
            var cpinResponse = await SendCommand(connection, "CPIN", cancellationToken);
            if (cpinResponse != null && cpinResponse.Contains("OK"))
            {
                var data = ExtractData(cpinResponse);
                var simReady = data.Contains("READY") ? 1.0 : 0.0;
                telemetryBatch.Add(new TelemetryStream(
                    device.Id, "sim-status", "sim-status", simReady, "status", timestamp, 0, 1));
            }
            state.LastCpinAt = timestamp;
        }

        // Device Info - IMEI, IMSI, Serial, etc. (every 30 min, only in idle mode)
        if (!state.IsInCall && timestamp >= state.LastDeviceInfoAt + deviceInfoInterval)
        {
            await PollDeviceInfoAsync(device, connection, telemetryRepo, context, timestamp, cancellationToken);
            state.LastDeviceInfoAt = timestamp;
        }

        if (telemetryBatch.Count > 0)
        {
            await telemetryRepo.SaveBatchAsync(telemetryBatch, cancellationToken);

            device.MarkTelemetryReceived();
            await context.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Polled {DeviceName}: CPAS={Cpas} RSSI={Rssi} BER={Ber} Mode={Mode} CSQdue={CsqDue}",
                device.DeviceName,
                state.IsInCall ? "ACTIVE" : "IDLE",
                telemetryBatch.FirstOrDefault(t => t.MetricName == "rssi")?.Value,
                telemetryBatch.FirstOrDefault(t => t.MetricName == "ber")?.Value,
                state.IsInCall ? $"FAST({CsqActiveInterval.TotalSeconds}s)" : $"SLOW({CsqIdleInterval.TotalSeconds}s)",
                state.LastCsqAt);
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

    private static (double Lat, double Lon, double? Alt)? ParseGpsResponse(string data)
    {
        // Response format: +GPSR: <lat>,<lon>,<alt> or +UGIND: <lat>,<lon>,<alt>,...
        var colonIdx = data.IndexOf(':');
        if (colonIdx < 0) return null;

        var coordsStr = data[(colonIdx + 1)..].Trim();
        var parts = coordsStr.Split(',', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2) return null;

        if (double.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var lat) &&
            double.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var lon))
        {
            double? alt = null;
            if (parts.Length >= 3 &&
                double.TryParse(parts[2].Trim(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var altVal))
                alt = altVal;

            return (lat, lon, alt);
        }

        return null;
    }

    private async Task PollDeviceInfoAsync(
        Device device,
        IConnection connection,
        ITelemetryRepository telemetryRepo,
        IApplicationDbContext context,
        DateTime timestamp,
        CancellationToken ct)
    {
        var infoCommands = new (string cmd, string metric)[]
        {
            ("CGSN", "imei"),
            ("CIMI", "imsi"),
            ("GSN", "serial"),
            ("CGMI", "manufacturer"),
            ("CGMM", "model"),
            ("COPS?", "operator"),
        };

        string? imei = null, imsi = null, serial = null, manufacturer = null, model = null, operator_ = null;

        foreach (var (cmd, metric) in infoCommands)
        {
            try
            {
                var response = await SendCommand(connection, cmd, ct);
                if (response != null && response.Contains("OK"))
                {
                    var data = ExtractData(response);
                    switch (metric)
                    {
                        case "imei": imei = data.Trim(); break;
                        case "imsi": imsi = data.Replace("+CIMI:", "").Replace("\"", "").Trim(); break;
                        case "serial": serial = data.Trim(); break;
                        case "manufacturer": manufacturer = data.Trim(); break;
                        case "model": model = data.Trim(); break;
                        case "operator":
                            var match = System.Text.RegularExpressions.Regex.Match(data, @"""(\d+)""");
                            operator_ = match.Success ? match.Groups[1].Value : data.Replace("+COPS:", "").Trim();
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to poll device info: {Metric}", metric);
            }
        }

        // Update device identity and detect changes
        var changed = device.UpdateDeviceIdentity(imei, imsi, operator_, model, manufacturer);
        if (changed)
        {
            _logger.LogWarning("Device identity changed for {DeviceName}: IMEI={IMEI}, IMSI={IMSI}, Operator={Op}",
                device.DeviceName, imei ?? "null", imsi ?? "null", operator_ ?? "null");
            await context.SaveChangesAsync(ct);
        }
    }

    private static TimeSpan ComputeFailureBackoff(int consecutiveFailures)
    {
        // 30s, 60s, 120s, ... capped at the idle poll interval (default 900s).
        var seconds = 30d * Math.Pow(2, Math.Min(consecutiveFailures - 1, 10));
        var max = IdlePollInterval.TotalSeconds;
        return TimeSpan.FromSeconds(Math.Min(seconds, max));
    }

    private static bool IsConnectionFailure(Exception ex) =>
        ex is System.IO.IOException
            or System.TimeoutException
            or InvalidOperationException
            or UnauthorizedAccessException;

    private async Task TryForceReconnectAsync(Device device, IAdapterHost adapterHost, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(device.AdapterId))
            return;

        try
        {
            var adapterInstance = await adapterHost.GetAdapterInstanceAsync(device.AdapterId, cancellationToken);
            if (adapterInstance == null)
                return;

            _logger.LogInformation(
                "Force reconnect adapter {AdapterId} for device {DeviceName} after connection failure",
                device.AdapterId, device.DeviceName);

            await adapterInstance.DisconnectAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to force reconnect adapter {AdapterId} for device {DeviceName}",
                device.AdapterId, device.DeviceName);
        }
    }

    private class DevicePollState
    {
        public DateTime NextPollAt { get; set; }
        public bool IsInCall { get; set; }
        public int ConsecutiveFailures { get; set; }
        public DateTime LastCsqAt { get; set; }
        public DateTime LastCregAt { get; set; }
        public DateTime LastCpinAt { get; set; }
        public DateTime LastDeviceInfoAt { get; set; }
        public int CpasZeroCount { get; set; }
    }
}
