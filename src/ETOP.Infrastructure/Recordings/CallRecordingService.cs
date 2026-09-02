using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Recordings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Recordings;

public interface ICallRecordingService
{
    Task<CallRecording?> StartRecordingAsync(Guid tenantId, Guid deviceId, string phoneNumber, string asteriskChannel, string asteriskUniqueId, string? callerInfo = null, CancellationToken ct = default);
    Task StopRecordingAsync(string asteriskChannel, CancellationToken ct = default);
    Task<List<CallRecording>> GetRecordingsAsync(Guid tenantId, Guid deviceId, CancellationToken ct = default);
    Task<CallRecording?> GetRecordingAsync(Guid id, CancellationToken ct = default);
    Task<int> FinalizeOrphanedRecordingsAsync(CancellationToken ct = default);
}

public class CallRecordingService : ICallRecordingService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAsteriskAmiClient _amiClient;
    private readonly ILogger<CallRecordingService> _logger;
    private readonly Dictionary<string, ActiveRecordingSession> _activeSessions = new();

    public CallRecordingService(
        IServiceScopeFactory scopeFactory,
        IAsteriskAmiClient amiClient,
        ILogger<CallRecordingService> logger)
    {
        _scopeFactory = scopeFactory;
        _amiClient = amiClient;
        _logger = logger;

        _amiClient.OnEvent += HandleAmiEvent;
    }

    public bool IsConnected => _amiClient.IsConnected;

    private void HandleAmiEvent(AsteriskEvent evt)
    {
        try
        {
            switch (evt.Event)
            {
                case "Newchannel":
                    HandleNewChannel(evt);
                    break;
                case "Hangup":
                    HandleHangup(evt);
                    break;
                case "MixMonitorStart":
                    HandleMixMonitorStart(evt);
                    break;
                case "MixMonitorStop":
                    HandleMixMonitorStop(evt);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling AMI event: {Event}", evt.Event);
        }
    }

    private void HandleNewChannel(AsteriskEvent evt)
    {
        if (!evt.Headers.TryGetValue("Channel", out var channel)) return;
        if (!evt.Headers.TryGetValue("Uniqueid", out var uniqueId)) return;

        _logger.LogInformation("New AMI channel: {Channel} (ID: {Uniqueid})", channel, uniqueId);

        // Track for future monitoring
        _activeSessions[uniqueId] = new ActiveRecordingSession
        {
            Channel = channel,
            UniqueId = uniqueId,
            StartedAt = DateTime.UtcNow
        };
    }

    private void HandleMixMonitorStart(AsteriskEvent evt)
    {
        if (!evt.Headers.TryGetValue("Channel", out var channel)) return;
        if (!evt.Headers.TryGetValue("File", out var file)) return;

        _logger.LogInformation("MixMonitor started on {Channel}: {File}", channel, file);
    }

    private void HandleMixMonitorStop(AsteriskEvent evt)
    {
        if (!evt.Headers.TryGetValue("Channel", out var channel)) return;

        _logger.LogInformation("MixMonitor stopped on {Channel}", channel);

        if (_activeSessions.TryGetValue(channel, out var session))
        {
            _ = StopRecordingAsync(channel);
        }
    }

    private void HandleHangup(AsteriskEvent evt)
    {
        if (!evt.Headers.TryGetValue("Channel", out var channel)) return;
        if (!evt.Headers.TryGetValue("Uniqueid", out var uniqueId)) return;

        _logger.LogInformation("Hangup on {Channel} (ID: {Uniqueid})", channel, uniqueId);

        if (_activeSessions.TryGetValue(channel, out var session))
        {
            _ = FinalizeRecordingAsync(session);
            _activeSessions.Remove(channel);
        }
    }

    public async Task<CallRecording?> StartRecordingAsync(
        Guid tenantId, Guid deviceId, string phoneNumber,
        string asteriskChannel, string asteriskUniqueId,
        string? callerInfo = null,
        CancellationToken ct = default)
    {
        try
        {
            var recording = new CallRecording
            {
                TenantId = tenantId,
                DeviceId = deviceId,
                PhoneNumber = phoneNumber,
                Direction = "Outbound",
                StartedAt = DateTime.UtcNow,
                Status = "Recording",
                AsteriskChannel = asteriskChannel,
                AsteriskUniqueId = asteriskUniqueId,
                RecordingPath = asteriskUniqueId + ".wav",
                Format = "wav",
                SampleRate = 8000,
                CallerInfo = callerInfo
            };

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            context.Set<CallRecording>().Add(recording);
            await context.SaveChangesAsync(ct);

            _activeSessions[asteriskChannel] = new ActiveRecordingSession
            {
                Channel = asteriskChannel,
                UniqueId = asteriskUniqueId,
                StartedAt = DateTime.UtcNow,
                RecordingId = recording.Id
            };

            _logger.LogInformation("Recording started: {Id} on {Channel}", recording.Id, asteriskChannel);
            return recording;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start recording for channel {Channel}", asteriskChannel);
            return null;
        }
    }

    public async Task StopRecordingAsync(string asteriskChannel, CancellationToken ct = default)
    {
        if (!_activeSessions.TryGetValue(asteriskChannel, out var session)) return;

        try
        {
            await _amiClient.StopMonitorAsync(session.Channel, ct);
            await FinalizeRecordingAsync(session, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stop recording for channel {Channel}", asteriskChannel);
        }
        finally
        {
            _activeSessions.Remove(asteriskChannel);
        }
    }

    private async Task FinalizeRecordingAsync(ActiveRecordingSession session, CancellationToken ct = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

            CallRecording? recording;
            if (session.RecordingId.HasValue)
            {
                recording = await context.Set<CallRecording>()
                    .FirstOrDefaultAsync(r => r.Id == session.RecordingId.Value, ct);
            }
            else
            {
                recording = await context.Set<CallRecording>()
                    .FirstOrDefaultAsync(r => r.AsteriskUniqueId == session.UniqueId, ct);
            }

            if (recording != null)
            {
                recording.EndedAt = DateTime.UtcNow;
                recording.DurationSeconds = (int)(recording.EndedAt.Value - recording.StartedAt).TotalSeconds;
                recording.Status = "Completed";
                await context.SaveChangesAsync(ct);

                _logger.LogInformation("Recording finalized: {Id}, Duration: {Duration}s",
                    recording.Id, recording.DurationSeconds);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to finalize recording for {UniqueId}", session.UniqueId);
        }
    }

    public async Task<List<CallRecording>> GetRecordingsAsync(Guid tenantId, Guid deviceId, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        return await context.Set<CallRecording>()
            .Where(r => r.TenantId == tenantId && r.DeviceId == deviceId)
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync(ct);
    }

    public async Task<int> FinalizeOrphanedRecordingsAsync(CancellationToken ct = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

            var cutoff = DateTime.UtcNow.AddMinutes(-5);
            var orphaned = await context.Set<CallRecording>()
                .Where(r => r.Status == "Recording" && r.StartedAt < cutoff)
                .ToListAsync(ct);

            if (orphaned.Count == 0) return 0;

            foreach (var rec in orphaned)
            {
                rec.EndedAt = rec.StartedAt.AddSeconds(30); // estimate 30s duration
                rec.DurationSeconds = 30;
                rec.Status = "Completed";
                _logger.LogInformation("Finalized orphaned recording: {Id} (was stuck in Recording status)", rec.Id);
            }

            await context.SaveChangesAsync(ct);
            return orphaned.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to finalize orphaned recordings");
            return 0;
        }
    }

    public async Task<CallRecording?> GetRecordingAsync(Guid id, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        return await context.Set<CallRecording>()
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }
}

public class ActiveRecordingSession
{
    public string Channel { get; set; } = string.Empty;
    public string UniqueId { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public Guid? RecordingId { get; set; }
}
