using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Recordings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ETOP.Infrastructure.Recordings;

public interface IAsteriskCallService
{
    Task<CallResult> DialAsync(Guid tenantId, Guid deviceId, string phoneNumber, CancellationToken ct = default);
    Task<bool> HangupAsync(string channel, CancellationToken ct = default);
    bool IsCallActive { get; }
    string? ActiveChannel { get; }
    string? ActivePhoneNumber { get; }
    DateTime? CallStartedAt { get; }
}

public class CallResult
{
    public bool Success { get; set; }
    public string? Channel { get; set; }
    public string? RecordingId { get; set; }
    public string? Error { get; set; }
    public TimeSpan Duration { get; set; }
}

public class AsteriskCallService : IAsteriskCallService
{
    private readonly IAsteriskAmiClient _amiClient;
    private readonly ICallRecordingService _recordingService;
    private readonly AsteriskCallConfig _config;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AsteriskCallService> _logger;

    public bool IsCallActive { get; private set; }
    public string? ActiveChannel { get; private set; }
    public string? ActivePhoneNumber { get; private set; }
    public DateTime? CallStartedAt { get; private set; }

    public AsteriskCallService(
        IAsteriskAmiClient amiClient,
        ICallRecordingService recordingService,
        IOptions<AsteriskCallConfig> config,
        IServiceScopeFactory scopeFactory,
        ILogger<AsteriskCallService> logger)
    {
        _amiClient = amiClient;
        _recordingService = recordingService;
        _config = config.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;

        _amiClient.OnEvent += HandleAmiEvent;

        _checkTimer = new Timer(async _ => await CheckChannelStateAsync(), null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
    }

    private Timer? _checkTimer;

    private async Task CheckChannelStateAsync()
    {
        try
        {
            // Detect if backend says "in call" but the channel is gone
            if (IsCallActive && !string.IsNullOrEmpty(ActiveChannel))
            {
                var isAlive = await IsChannelAliveAsync(ActiveChannel);
                if (!isAlive)
                {
                    _logger.LogInformation("Periodic check: channel {Channel} no longer alive, clearing state", ActiveChannel);
                    IsCallActive = false;
                    ActiveChannel = null;
                    ActivePhoneNumber = null;
                    CallStartedAt = null;
                }
            }

            // Detect calls originated outside ETOP (e.g. Zoiper / physical phone)
            // that the backend wasn't told about. Look for PJSIP/addpac_isatdock-XXX
            // channels and see if any is currently bridged and ringing/answered.
            await DetectExternalCallsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in periodic channel check");
        }
    }

    private DateTime _lastExternalDetect = DateTime.MinValue;

    private async Task DetectExternalCallsAsync()
    {
        // Throttle detection: only run every 3s to avoid hammering Asterisk
        if ((DateTime.UtcNow - _lastExternalDetect).TotalSeconds < 3) return;
        _lastExternalDetect = DateTime.UtcNow;

        try
        {
            var result = await _amiClient.ExecuteCliCommandAsync(
                "core show channels like PJSIP/addpac_isatdock", CancellationToken.None);

            // If backend already has an active call, skip detection
            if (IsCallActive) return;

            // Parse output: look for lines that contain "PJSIP/addpac_isatdock-XXXXX"
            // and have State != "Down" (i.e. they are in use)
            var lines = (result ?? string.Empty)
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            bool foundExternal = false;
            string? externalChannel = null;

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith("PJSIP/addpac_isatdock-"))
                {
                    // Skip header / footer / channel state "Down"
                    if (line.Contains(" Down ") || line.Contains("(None)"))
                        continue;

                    // Heuristic: a real call has non-empty "Location" and
                    // State != Down. Examples that we want to pick up:
                    //   PJSIP/addpac_isatdock-00000071  <ChannelId>  Up
                    if (line.Contains(" Up ") || line.Contains(" Ring ") || line.Contains(" Ringing "))
                    {
                        // Extract channel name (first token)
                        externalChannel = line.Split(' ', 2)[0];
                        foundExternal = true;
                        break;
                    }
                }
            }

            if (foundExternal && !string.IsNullOrEmpty(externalChannel))
            {
                _logger.LogInformation("Detected external call on {Channel} (not originated by ETOP)", externalChannel);
                ActiveChannel = externalChannel;
                ActivePhoneNumber = "(external call)";
                CallStartedAt = DateTime.UtcNow;
                IsCallActive = true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error detecting external calls");
        }
    }

    private async Task<bool> IsChannelAliveAsync(string channel)
    {
        try
        {
            var result = await _amiClient.ExecuteCliCommandAsync($"core show channels like {channel}", CancellationToken.None);
            return !string.IsNullOrEmpty(result) && result.Contains(channel);
        }
        catch
        {
            return true;
        }
    }

    private async Task CleanupStaleTrunkChannelsAsync()
    {
        try
        {
            // If the backend already thinks a call is active, force-hangup
            // that channel so Asterisk releases the ADDPAC trunk.
            if (IsCallActive && !string.IsNullOrEmpty(ActiveChannel))
            {
                _logger.LogInformation("Cleanup: force-hanging up stale active channel {Channel}", ActiveChannel);
                await _amiClient.HangupChannelAsync(ActiveChannel, CancellationToken.None);
                IsCallActive = false;
                ActiveChannel = null;
                ActivePhoneNumber = null;
                CallStartedAt = null;
            }

            // Always ask Asterisk for any lingering PJSIP/addpac_isatdock-*
            // channels and hangup anything that is still in the trunk's
            // outbound leg from a previous (BUSY) attempt.
            var result = await _amiClient.ExecuteCliCommandAsync(
                "core show channels like PJSIP/addpac_isatdock", CancellationToken.None);
            if (string.IsNullOrEmpty(result)) return;

            foreach (var raw in result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = raw.Trim();
                if (!line.StartsWith("PJSIP/addpac_isatdock-")) continue;
                // Skip the header line
                if (line.Contains("Channel") && line.Contains("Location")) continue;

                var channelName = line.Split(' ', 2)[0];
                _logger.LogInformation("Cleanup: hanging up stale trunk channel {Channel}", channelName);
                try
                {
                    await _amiClient.HangupChannelAsync(channelName, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Cleanup: failed to hangup {Channel}", channelName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during stale trunk channel cleanup");
        }
    }

    private void HandleAmiEvent(AsteriskEvent evt)
    {
        if (evt.Event == "Hangup" && evt.Headers.TryGetValue("Channel", out var ch))
        {
            if (ch == ActiveChannel)
            {
                _logger.LogInformation("AMI Hangup event on active channel {Channel}", ch);
                IsCallActive = false;
                ActiveChannel = null;
                ActivePhoneNumber = null;
                CallStartedAt = null;
            }
        }
    }

    public async Task<CallResult> DialAsync(Guid tenantId, Guid deviceId, string phoneNumber, CancellationToken ct = default)
    {
        if (!_config.Enabled)
            return new CallResult { Success = false, Error = "Asterisk call routing is disabled" };

        if (!_amiClient.IsConnected)
            return new CallResult { Success = false, Error = "AMI not connected" };

        // Clean up any stale PJSIP/addpac_isatdock channels that may be stuck in BUSY
        // state from a previous call. This forces the ADDPAC to release its
        // outgoing channel before we attempt a new dial.
        await CleanupStaleTrunkChannelsAsync();

        var startTime = DateTime.UtcNow;

        var digitsOnly = new string(phoneNumber.Where(char.IsDigit).ToArray());
        var withInternationalPrefix = phoneNumber.StartsWith("+")
            ? "00" + digitsOnly
            : digitsOnly;
        var fullNumber = _config.DialPrefix + withInternationalPrefix;
        var originateChannel = $"Local/{fullNumber}@from-internal/n";
        var context = string.Empty;
        var extension = string.Empty;
        var callerId = $"\"{_config.OriginateExtension}\" <{_config.OriginateExtension}>";

        var capturedChannel = string.Empty;
        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnAmiEvent(AsteriskEvent evt)
        {
            if (evt.Event is "Newchannel" or "Newstate" or "ChannelConnected")
            {
                if (evt.Headers.TryGetValue("Channel", out var ch) &&
                    ch.StartsWith("PJSIP/") &&
                    ch.Contains(_config.SipTrunk, StringComparison.OrdinalIgnoreCase))
                {
                    capturedChannel = ch;
                    _logger.LogInformation("Captured trunk channel from AMI event: {Channel}", ch);
                    tcs.TrySetResult(ch);
                }
            }
        }

        _amiClient.OnEvent += OnAmiEvent;
        try
        {
            _logger.LogInformation(
                "AMI Originate Local: Channel={Channel}, CallerID={CallerId}",
                originateChannel, callerId);

            var result = await _amiClient.OriginateCallAsync(
                channel: originateChannel,
                context: context,
                extension: extension,
                timeout: _config.CallTimeoutSeconds,
                callerId: callerId,
                async: true,
                ct: ct);

            if (result != "Success")
            {
                _logger.LogWarning("AMI Originate failed: {Result}", result);
                return new CallResult
                {
                    Success = false,
                    Error = $"AMI Originate failed: {result}",
                    Duration = DateTime.UtcNow - startTime
                };
            }

            await Task.Delay(2000, ct);

            var completedTask = await Task.WhenAny(tcs.Task, Task.Delay(3000, ct));
            if (completedTask == tcs.Task)
                capturedChannel = await tcs.Task;

            if (string.IsNullOrEmpty(capturedChannel))
            {
                _logger.LogInformation("Attempting CLI channel discovery via AMI Command");
                capturedChannel = await DiscoverChannelViaCliAsync(ct);
            }

            if (string.IsNullOrEmpty(capturedChannel))
                capturedChannel = $"PJSIP/{_config.SipTrunk}-{fullNumber}";

            ActiveChannel = capturedChannel;
            IsCallActive = true;
            ActivePhoneNumber = phoneNumber;
            CallStartedAt = DateTime.UtcNow;

            _logger.LogInformation("Call initiated via Asterisk: {Originate} -> Trunk: {Trunk}",
                originateChannel, capturedChannel);

            var recording = await StartRecordingAsync(tenantId, deviceId, phoneNumber, capturedChannel, ct);

            return new CallResult
            {
                Success = true,
                Channel = capturedChannel,
                RecordingId = recording?.Id.ToString(),
                Duration = DateTime.UtcNow - startTime
            };
        }
        finally
        {
            _amiClient.OnEvent -= OnAmiEvent;
        }
    }

    private async Task<string?> DiscoverChannelViaCliAsync(CancellationToken ct)
    {
        try
        {
            var result = await _amiClient.ExecuteCliCommandAsync("core show channels like addpac_isatdock", ct);
            _logger.LogInformation("CLI core show channels result: {Result}", result);

            if (string.IsNullOrEmpty(result)) return null;

            var lines = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.Contains(_config.SipTrunk, StringComparison.OrdinalIgnoreCase) &&
                    (line.Contains("Up", StringComparison.OrdinalIgnoreCase) || line.Contains("Ring", StringComparison.OrdinalIgnoreCase)))
                {
                    var trimmedLine = line.Trim();
                    var firstSpace = trimmedLine.IndexOf(' ');
                    if (firstSpace > 0)
                    {
                        var channelName = trimmedLine.Substring(0, firstSpace);
                        _logger.LogInformation("Discovered active trunk channel: {Channel}", channelName);
                        return channelName;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to discover channel via CLI");
        }

        return null;
    }

    private async Task<CallRecording?> StartRecordingAsync(
        Guid tenantId, Guid deviceId, string phoneNumber, string channel, CancellationToken ct)
    {
        try
        {
            var safeFilename = channel.Replace("/", "_").Replace("-", "_");
            var filename = $"etop_{safeFilename}_{DateTime.UtcNow:yyyyMMdd_HHmmss}";

            await Task.Delay(2000, ct);

            var monitorOk = false;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                var monitorResult = await _amiClient.MonitorChannelAsync(channel, filename, ct);
                if (monitorResult)
                {
                    monitorOk = true;
                    _logger.LogInformation("Monitor started (attempt {Attempt}) on {Channel}", attempt, channel);
                    break;
                }
                _logger.LogWarning("Monitor attempt {Attempt} failed on {Channel}, retrying", attempt, channel);
                await Task.Delay(1500, ct);
            }

            var mixOk = false;
            if (!monitorOk)
            {
                _logger.LogInformation("Falling back to MixMonitor action for {Channel}", channel);
                mixOk = await _amiClient.MixMonitorActionAsync(channel, filename, ct);
                if (!mixOk)
                {
                    _logger.LogInformation("Falling back to MixMonitor CLI for {Channel}", channel);
                    mixOk = await _amiClient.MixMonitorChannelAsync(channel, filename, ct);
                }
            }

            var recording = await _recordingService.StartRecordingAsync(
                tenantId, deviceId, phoneNumber, channel, filename, ct);

            if (recording != null)
                _logger.LogInformation("Recording metadata saved: {Id} on {Channel} (Monitor={Monitor}, Mix={Mix})",
                    recording.Id, channel, monitorOk, mixOk);
            else
                _logger.LogWarning("Failed to save recording metadata for {Channel}", channel);

            return recording;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to start recording (non-critical)");
            return null;
        }
    }

    public async Task<bool> HangupAsync(string channel, CancellationToken ct = default)
    {
        try
        {
            var result = await _amiClient.HangupChannelAsync(channel, ct);
            if (result == "Success")
            {
                _logger.LogInformation("Hangup sent to {Channel}", channel);
                IsCallActive = false;
                ActiveChannel = null;
                ActivePhoneNumber = null;
                CallStartedAt = null;
                return true;
            }
            _logger.LogWarning("Hangup failed for {Channel}: {Result}", channel, result);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error hanging up {Channel}", channel);
            return false;
        }
    }
}
