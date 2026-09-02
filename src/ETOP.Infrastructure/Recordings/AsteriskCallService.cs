using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using ETOP.Domain.Recordings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ETOP.Infrastructure.Recordings;

public interface IAsteriskCallService
{
    Task<CallResult> DialAsync(Guid tenantId, Guid deviceId, string phoneNumber, string? callerInfo = null, CancellationToken ct = default);
    Task<bool> HangupAsync(string channel, CancellationToken ct = default);
    Task ForceHangupActiveCallAsync(CancellationToken ct = default);
    void SetLastCallerInfo(string callerInfo);
    bool IsCallActive { get; }
    Guid? ActiveDeviceId { get; }
    string? ActiveChannel { get; }
    string? ActivePhoneNumber { get; }
    DateTime? CallStartedAt { get; }
    DateTime? LastCallEndedAt { get; }
    string? ActiveMixMonitorFile { get; }
    bool IsInCooldown { get; }
    double CooldownRemaining { get; }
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
    private readonly object _stateLock = new();

    public bool IsCallActive { get; private set; }
    public Guid? ActiveDeviceId { get; private set; }
    public string? ActiveChannel { get; private set; }
    public string? ActivePhoneNumber { get; private set; }
    public DateTime? CallStartedAt { get; private set; }
    public DateTime? LastCallEndedAt { get; private set; }
    public string? ActiveMixMonitorFile { get; private set; }
    public bool IsInCooldown => LastCallEndedAt.HasValue && CooldownRemaining > 0;
    public double CooldownRemaining => LastCallEndedAt.HasValue
        ? Math.Max(0, _config.CallCooldownSeconds - (DateTime.UtcNow - LastCallEndedAt.Value).TotalSeconds)
        : 0;
    private bool _userInitiatedCall;
    private string? _lastCallerInfo;

    public void SetLastCallerInfo(string callerInfo)
    {
        _lastCallerInfo = callerInfo;
    }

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

    private void ClearCallState()
    {
        lock (_stateLock)
        {
            IsCallActive = false;
            _userInitiatedCall = false;
            ActiveDeviceId = null;
            ActiveChannel = null;
            ActivePhoneNumber = null;
            CallStartedAt = null;
            ActiveMixMonitorFile = null;
            LastCallEndedAt = DateTime.UtcNow;
        }
    }

    private Timer? _checkTimer;

    private async Task CheckChannelStateAsync()
    {
        try
        {
            // Detect external calls (like WebRTC direct dials) before checking IsCallActive
            await DetectExternalCallsAsync();

            bool callActive;
            DateTime? callStarted;
            lock (_stateLock)
            {
                callActive = IsCallActive;
                callStarted = CallStartedAt;
            }

            if (!callActive) return;

            // Grace period: allow 30 seconds for the channel to fully establish before we consider it dead
            if (callStarted.HasValue && (DateTime.UtcNow - callStarted.Value).TotalSeconds < 30)
            {
                return;
            }

            // Detect if backend says "in call" but the channel is gone
            if (callActive)
            {
                // Check if ANY PJSIP/addpac_isatdock channel is still active
                // (not just the specific channel we captured, because
                // channels can be recreated with new IDs after hangup)
                var anyActive = await AnyTrunkChannelActiveAsync();
                if (!anyActive)
                {
                    _logger.LogInformation("Periodic check: no trunk channels active, clearing state");
                    ClearCallState();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in periodic channel check");
        }
    }

    private async Task<bool> AnyTrunkChannelActiveAsync()
    {
        try
        {
            var result = await _amiClient.ExecuteCliCommandAsync("core show channels concise", CancellationToken.None);
            if (string.IsNullOrEmpty(result)) return false;

            var lines = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.Contains(_config.SipTrunk, StringComparison.OrdinalIgnoreCase))
                {
                    var parts = line.Split('!');
                    if (parts.Length < 5) continue;

                    var state = parts[4];
                    if (!state.Equals("Down", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogDebug("Trunk channel still active: {Line}", line);
                        return true;
                    }
                }
            }
            return false;
        }
        catch
        {
            return true; // On error, assume still alive to be safe
        }
    }

    private DateTime _lastExternalDetect = DateTime.MinValue;

    private async Task DetectExternalCallsAsync()
    {
        // Skip if a user-initiated call is in progress (DialAsync)
        if (_userInitiatedCall)
        {
            _logger.LogDebug("DetectExternalCalls: skipping - user-initiated call in progress");
            return;
        }

        // Throttle detection: only run every 3s to avoid hammering Asterisk
        if ((DateTime.UtcNow - _lastExternalDetect).TotalSeconds < 3) return;
        _lastExternalDetect = DateTime.UtcNow;

        // Skip if a ForceHangup just happened (within last 5 seconds)
        // This prevents starting MixMonitor on channels that are being destroyed
        if (LastCallEndedAt.HasValue && (DateTime.UtcNow - LastCallEndedAt.Value).TotalSeconds < 5)
        {
            _logger.LogDebug("DetectExternalCalls: skipping - recent hangup within 5s cooldown");
            return;
        }

        try
        {
            var result = await _amiClient.ExecuteCliCommandAsync("core show channels concise", CancellationToken.None);
            if (string.IsNullOrEmpty(result)) return;

            var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            bool foundExternal = false;
            string? externalChannel = null;
            bool isUserWebRTCCall = false;

            // First pass: check if any WebRTC extension (PJSIP/555-*) is active
            // If so, any trunk call is user-initiated from ETOP, not external
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith("PJSIP/555-"))
                {
                    var parts = line.Split('!');
                    if (parts.Length >= 5 && !parts[4].Equals("Down", StringComparison.OrdinalIgnoreCase))
                    {
                        isUserWebRTCCall = true;
                        break;
                    }
                }
            }

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith("PJSIP/addpac_isatdock-"))
                {
                    // In concise mode, format is: Channel!Context!Exten!Priority!State!Application!Data!CallerIDNum!CallerIDName!AccountCode!AmaFlags!Duration!BridgedChannel
                    var parts = line.Split('!');
                    if (parts.Length < 5) continue;

                    var channelName = parts[0];
                    var state = parts[4];

                    // Heuristic: a real call has State != Down
                    if (!state.Equals("Down", StringComparison.OrdinalIgnoreCase))
                    {
                        var exten = parts.Length > 2 ? parts[2] : "";
                        var callerId = parts.Length > 7 ? parts[7] : "";
                        var displayNum = !string.IsNullOrEmpty(exten) && exten != "s" ? exten : (!string.IsNullOrEmpty(callerId) ? callerId : "(WebRTC Call)");
                        if (displayNum.StartsWith("9") && displayNum.Length > 1) displayNum = displayNum.Substring(1);

                        externalChannel = channelName;
                        foundExternal = true;
                        ActivePhoneNumber = displayNum;
                        break;
                    }
                }
            }

            if (foundExternal && !string.IsNullOrEmpty(externalChannel))
            {
                if (!IsCallActive || ActiveChannel != externalChannel)
                {
                    var callerLabel = isUserWebRTCCall
                        ? (!string.IsNullOrEmpty(_lastCallerInfo) ? $"WebRTC: {_lastCallerInfo}" : "WebRTC")
                        : "External";
                    _logger.LogInformation("Detected call on {Channel} with number {PhoneNumber} (WebRTC={IsWebRTC})", externalChannel, ActivePhoneNumber, isUserWebRTCCall);
                    ActiveChannel = externalChannel;
                    CallStartedAt = DateTime.UtcNow;
                    IsCallActive = true;
                    
                    // Start MixMonitor and save recording for external call
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                    var device = db.Set<Device>().FirstOrDefault(d => d.Status != DeviceStatus.Decommissioned && !string.IsNullOrEmpty(d.AdapterId));
                    if (device != null)
                    {
                        ActiveDeviceId = device.Id;
                        var safeFilename = externalChannel.Replace("/", "_").Replace("-", "_");
                        var filename = $"etop_{safeFilename}_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
                        ActiveMixMonitorFile = $"/var/spool/asterisk/monitor/{filename}.wav";
                        
                        _ = _amiClient.ExecuteCliCommandAsync($"mixmonitor start {externalChannel} \"/var/spool/asterisk/monitor/{filename}.wav\"", CancellationToken.None);
                        
                        var recordingService = scope.ServiceProvider.GetRequiredService<ICallRecordingService>();
                        _ = recordingService.StartRecordingAsync(device.TenantId, device.Id, ActivePhoneNumber ?? "(External Call)", externalChannel, filename, callerLabel, CancellationToken.None);
                    }
                    else
                    {
                        ActiveMixMonitorFile = $"call_webrtc_{DateTime.UtcNow:yyyyMMdd_HHmmss}.wav";
                        _ = _amiClient.ExecuteCliCommandAsync($"mixmonitor start {externalChannel} {ActiveMixMonitorFile}", CancellationToken.None);
                    }
                }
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
                IsCallActive = false; ActiveDeviceId = null;
                LastCallEndedAt = DateTime.UtcNow;
                ActiveChannel = null;
                ActivePhoneNumber = null;
                CallStartedAt = null;
                ActiveMixMonitorFile = null;
            }

            // Hangup ALL PJSIP/addpac_isatdock-* channels using a direct
            // "core show channels" query (no filter) and parse for addpac
            var result = await _amiClient.ExecuteCliCommandAsync(
                "core show channels", CancellationToken.None);
            if (string.IsNullOrEmpty(result))
            {
                _logger.LogDebug("Cleanup: core show channels returned no output");
                return;
            }

            _logger.LogDebug("Cleanup: core show channels result: {Result}", result.Substring(0, Math.Min(200, result.Length)));

            foreach (var raw in result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = raw.Trim();
                // Look for actual PJSIP channels with the addpac_isatdock trunk name
                // Pattern: PJSIP/addpac_isatdock-000000b2 (with 6-8 hex chars suffix)
                if (System.Text.RegularExpressions.Regex.IsMatch(line, @"PJSIP/addpac_isatdock-[0-9a-f]{6,8}\b"))
                {
                    var channelName = line.Split(' ', 2)[0];
                    // Skip the header line that contains "Channel"
                    if (channelName.Contains("Channel")) continue;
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
            string? currentChannel;
            lock (_stateLock) { currentChannel = ActiveChannel; }
            if (ch == currentChannel)
            {
                _logger.LogInformation("AMI Hangup event on active channel {Channel}", ch);
                ClearCallState();
            }
        }
    }

    public async Task<CallResult> DialAsync(Guid tenantId, Guid deviceId, string phoneNumber, string? callerInfo = null, CancellationToken ct = default)
    {
        if (!_config.Enabled)
            return new CallResult { Success = false, Error = "Asterisk call routing is disabled" };

        if (!_amiClient.IsConnected)
        {
            _logger.LogWarning("AMI not connected. Attempting quick reconnect before dialing...");
            var connected = await _amiClient.ConnectAsync(ct);
            if (!connected)
            {
                return new CallResult { Success = false, Error = "AMI not connected" };
            }
        }

        // Clean up any stale PJSIP/addpac_isatdock channels that may be stuck in BUSY
        // state from a previous call. This forces the ADDPAC to release its
        // outgoing channel before we attempt a new dial.
        await CleanupStaleTrunkChannelsAsync();
        
        // Cooldown: wait at least CallCooldownSeconds between calls to let
        // the ADDPAC FXO port fully reset. Without this, rapid redial gets
        // '486 Busy Here' from the gateway.
        var cooldownWait = Math.Max(0, _config.CallCooldownSeconds - (DateTime.UtcNow - (LastCallEndedAt ?? DateTime.MinValue)).TotalSeconds);
        if (cooldownWait > 0)
        {
            _logger.LogInformation("Call cooldown active, waiting {Seconds:F1}s", cooldownWait);
            await Task.Delay(TimeSpan.FromSeconds(cooldownWait), ct);
        }

        // Wait 2 seconds to let the ADDPAC hardware fully release its FXO channel.
        // If we dial too quickly after a hangup, the gateway will return '486 Busy Here'.
        await Task.Delay(2000, ct);

        var startTime = DateTime.UtcNow;

        var digitsOnly = new string(phoneNumber.Where(char.IsDigit).ToArray());

        // Normalize to international format with 00 prefix
        // - "+CCNNNN" -> "00CCNNNN"
        // - "CCNNNN" (local, e.g. "946268130") -> "00CCNNNN"
        // - "00NNNNN" (already international) -> unchanged
        string normalizedNumber;
        if (phoneNumber.StartsWith("+"))
        {
            normalizedNumber = "00" + digitsOnly;
        }
        else if (digitsOnly.StartsWith("00") && digitsOnly.Length > 10)
        {
            normalizedNumber = digitsOnly;
        }
        else
        {
            // Local number without international prefix
            normalizedNumber = "00" + digitsOnly;
        }

        // For ETOP calls: do NOT prepend the dial prefix (9).
        // The 9 prefix is only needed when the phone extension 1003 dials
        // through FreePBX dialplan (pattern 9.) to route to the satellite trunk.
        // For ETOP, we pass the number directly to the Local channel.
        // The FreePBX Outbound Route has prepend 9 configured, so when
        // We MUST prepend 9 so the dialplan matches the 9. pattern.
        // The dialplan will then consume the 9 and dial the remaining number
        // to the addpac_isatdock trunk. This is the only way the Outbound
        // Route configured by the user will match the call.
        // normalizedNumber is already calculated above.
        var fullNumber = "9" + normalizedNumber;
        
        // Use the /n flag (noshort) to prevent Asterisk from optimizing
        // the two Local channels (;1 and ;2) into one. This ensures the bridge
        // is properly maintained with the ADDPAC until the call ends.
        var originateChannel = $"Local/{fullNumber}@from-internal/n";
        
        // MusicOnHold generates RTP audio that keeps the satellite link alive.
        // Wait(3600) does NOT produce RTP, causing satellite network to play busy tone.
        // "etop-silence" is a custom MOH class with silent audio files that generate
        // RTP packets without audible music - keeps satellite link alive silently.
        var application = "MusicOnHold";
        var data = "etop-silence";
        var callerId = $"\"{_config.OriginateExtension}\" <{_config.OriginateExtension}>";

        var capturedChannel = string.Empty;
        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnAmiEvent(AsteriskEvent evt)
        {
            if (evt.Event is "Newchannel" or "Newstate" or "ChannelConnected")
            {
                if (evt.Headers.TryGetValue("Channel", out var ch) &&
                    ch.StartsWith("PJSIP/") &&
                    ch.Contains("addpac"))
                {
                    tcs.TrySetResult(ch);
                }
            }
        }

        _amiClient.OnEvent += OnAmiEvent;
        _userInitiatedCall = true;
        try
        {
            _logger.LogInformation(
                "AMI Originate Channel={Channel}, App={App}, Data={Data}, CallerID={CallerId}",
                originateChannel, application ?? "(none)", data ?? "(none)", callerId);

            var result = await _amiClient.OriginateCallAsync(
                channel: originateChannel,
                context: null,
                extension: null,
                timeout: _config.CallTimeoutSeconds,
                callerId: callerId,
                async: true,
                application: application,
                data: data,
                ct: ct);

            if (result != "Success")
            {
                if (result.StartsWith("Error: ") && !_amiClient.IsConnected)
                {
                    _logger.LogWarning("AMI disconnected during Originate. Reconnecting and retrying once...");
                    var connected = await _amiClient.ConnectAsync(ct);
                    if (connected)
                    {
                        result = await _amiClient.OriginateCallAsync(
                            channel: originateChannel,
                            context: null,
                            extension: null,
                            timeout: _config.CallTimeoutSeconds,
                            callerId: callerId,
                            async: true,
                            application: application,
                            data: data,
                            ct: ct);
                    }
                }
            }

            if (result != "Success")
            {
                _logger.LogWarning("AMI Originate failed: {Result}. Setting cooldown to prevent rapid retry.", result);
                LastCallEndedAt = DateTime.UtcNow;
                return new CallResult
                {
                    Success = false,
                    Error = $"AMI Originate failed: {result}",
                    Duration = DateTime.UtcNow - startTime
                };
            }

            // Short wait so AMI event arrives before we check
            await Task.Delay(500, ct);

            var completedTask = await Task.WhenAny(tcs.Task, Task.Delay(1500, ct));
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
            ActiveDeviceId = deviceId;
            ActivePhoneNumber = phoneNumber;
            CallStartedAt = DateTime.UtcNow;

            _logger.LogInformation("Call initiated via Asterisk: {Originate} -> Trunk: {Trunk}",
                originateChannel, capturedChannel);

            // Start recording in background — don't block the API response on it.
            // The recording will be started asynchronously and the metadata saved.
            var recordingIdHolder = new string[1];
            _ = Task.Run(async () =>
            {
                try
                {
                    var rec = await StartRecordingAsync(tenantId, deviceId, phoneNumber, capturedChannel, callerInfo, CancellationToken.None);
                    if (rec != null) recordingIdHolder[0] = rec.Id.ToString();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Background recording start failed for {Channel}", capturedChannel);
                }
            });

            return new CallResult
            {
                Success = true,
                Channel = capturedChannel,
                RecordingId = null, // Recording starts async, ID not available immediately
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
            var result = await _amiClient.ExecuteCliCommandAsync("core show channels concise", ct);
            _logger.LogInformation("CLI core show channels concise result: {Result}", result);

            if (string.IsNullOrEmpty(result)) return null;

            var lines = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.Contains(_config.SipTrunk, StringComparison.OrdinalIgnoreCase))
                {
                    var parts = line.Split('!');
                    if (parts.Length < 5) continue;

                    var channelName = parts[0];
                    var state = parts[4];

                    if (state == "Up" || state == "Ring" || state == "Ringing")
                    {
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
        Guid tenantId, Guid deviceId, string phoneNumber, string channel, string? callerInfo, CancellationToken ct)
    {
        try
        {
            var safeFilename = channel.Replace("/", "_").Replace("-", "_");
            var filename = $"etop_{safeFilename}_{DateTime.UtcNow:yyyyMMdd_HHmmss}";

            // Short wait to let the bridge fully establish before starting monitor
            await Task.Delay(500, ct);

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
                await Task.Delay(800, ct);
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
                tenantId, deviceId, phoneNumber, channel, filename, callerInfo, ct);

            if (monitorOk || mixOk)
            {
                ActiveMixMonitorFile = $"/var/spool/asterisk/monitor/{filename}.wav";
                _logger.LogInformation("ActiveMixMonitorFile set: {File}", ActiveMixMonitorFile);
            }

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
            var success = false;

            // Step 1: Hangup the PJSIP trunk channel
            var result = await _amiClient.HangupChannelAsync(channel, ct);
            if (result == "Success")
            {
                _logger.LogInformation("Hangup sent to trunk channel {Channel}", channel);
                success = true;
            }
            else
            {
                _logger.LogWarning("Hangup failed for trunk channel {Channel}: {Result}", channel, result);
            }

            // Step 2: Force-hangup ALL related channels to release the ADDPAC FXO port.
            // This includes the Local channels (;1, ;2) that the Originate created.
            // Without this, the ADDPAC stays BUSY because the bridge holds the FXO port.
            await ForceHangupAllRelatedChannelsAsync(ct);

            // Clear state
            ClearCallState();

            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error hanging up {Channel}", channel);
            return false;
        }
    }

    public async Task ForceHangupActiveCallAsync(CancellationToken ct = default)
    {
        // Step 1: If we have a known active channel, hang it up via AMI FIRST
        string? channelToHangup = null;
        lock (_stateLock)
        {
            if (!string.IsNullOrEmpty(ActiveChannel))
            {
                channelToHangup = ActiveChannel;
                _logger.LogWarning("ForceHangupActiveCallAsync: hanging up known channel {Channel}", channelToHangup);
            }
        }

        if (!string.IsNullOrEmpty(channelToHangup))
        {
            try
            {
                await _amiClient.HangupChannelAsync(channelToHangup, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to hangup known channel {Channel}", channelToHangup);
            }
        }

        // Step 2: Clear state AFTER AMI hangup attempt
        ClearCallState();

        // Step 3: ALWAYS scan all active channels and kill any addpac trunk channel
        // This is the safety net that ensures the physical FXO port is released
        // even if our in-memory state was out of sync.
        try
        {
            var result = await _amiClient.ExecuteCliCommandAsync("core show channels concise", ct);
            if (!string.IsNullOrEmpty(result))
            {
                var lines = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    if (!line.Contains(_config.SipTrunk, StringComparison.OrdinalIgnoreCase)) continue;

                    var parts = line.Split('!');
                    if (parts.Length < 1) continue;

                    var channelName = parts[0].Trim();
                    if (string.IsNullOrEmpty(channelName) || channelName.Contains("Channel")) continue;

                    _logger.LogWarning("ForceHangupActiveCallAsync: killing trunk channel {Channel}", channelName);
                    try
                    {
                        await _amiClient.HangupChannelAsync(channelName, ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to hangup trunk channel {Channel}", channelName);
                    }
                }
            }

            // Also kill any Local/* channels bridged to from-internal
            if (!string.IsNullOrEmpty(result))
            {
                var lines = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    var parts = line.Split('!');
                    if (parts.Length < 3) continue;
                    var channelName = parts[0].Trim();
                    var context = parts.Length > 1 ? parts[1] : "";
                    if (channelName.StartsWith("Local/") && context.Contains("from-internal"))
                    {
                        _logger.LogWarning("ForceHangupActiveCallAsync: killing Local channel {Channel}", channelName);
                        try { await _amiClient.HangupChannelAsync(channelName, ct); }
                        catch { /* ignore */ }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during ForceHangupActiveCallAsync trunk scan");
        }
    }

    private async Task ForceHangupAllRelatedChannelsAsync(CancellationToken ct)
    {
        try
        {
            // Get ALL active channels from Asterisk
            var result = await _amiClient.ExecuteCliCommandAsync("core show channels concise", ct);
            if (string.IsNullOrEmpty(result)) return;

            // Find and hangup any PJSIP/addpac_isatdock-* channels
            // and any Local/* channels that are part of
            // a call we originated. This releases the ADDPAC FXO port.
            var lines = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                var parts = line.Split('!');
                if (parts.Length < 1) continue;

                var channelName = parts[0];

                // Only hangup channels related to our addpac trunk
                // or Local channels from from-internal context
                if (channelName.StartsWith("PJSIP/addpac_isatdock-") ||
                    (channelName.StartsWith("Local/") && channelName.Contains("@from-internal")))
                {
                    if (channelName.Contains("Channel")) continue;
                    _logger.LogInformation("Force-hangup: {Channel}", channelName);
                    try
                    {
                        await _amiClient.HangupChannelAsync(channelName, ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Force-hangup failed for {Channel}", channelName);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error force-hanging up channels");
        }
    }
}
