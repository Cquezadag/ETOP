using System.Collections.Concurrent;
using ETOP.Application.Devices.Ports;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Devices;

public class SessionManager : ISessionManager
{
    private readonly ConcurrentDictionary<string, DeviceSession> _sessions = new();
    private readonly TimeSpan _defaultSessionTimeout = TimeSpan.FromMinutes(5);
    private readonly ILogger<SessionManager> _logger;

    public SessionManager(ILogger<SessionManager> logger)
    {
        _logger = logger;
    }

    public Task<DeviceSession> GetOrCreateSessionAsync(string adapterId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        var existingSession = _sessions.Values
            .FirstOrDefault(s => s.AdapterId == adapterId && s.DeviceId == deviceId && s.IsActive);

        if (existingSession != null)
        {
            var extendedSession = existingSession with
            {
                LastActivityAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.Add(_defaultSessionTimeout)
            };
            _sessions.AddOrUpdate(existingSession.SessionId, extendedSession, (_, _) => extendedSession);
            return Task.FromResult(extendedSession);
        }

        var session = new DeviceSession
        {
            SessionId = Guid.NewGuid().ToString(),
            AdapterId = adapterId,
            DeviceId = deviceId,
            CreatedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.Add(_defaultSessionTimeout),
            IsActive = true,
            CommandsSent = 0,
            TelemetryReceived = 0
        };

        _sessions.TryAdd(session.SessionId, session);
        _logger.LogInformation("Created session {SessionId} for adapter {AdapterId}, device {DeviceId}",
            session.SessionId, adapterId, deviceId);

        return Task.FromResult(session);
    }

    public Task<DeviceSession?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return Task.FromResult(session);
    }

    public Task<IReadOnlyList<DeviceSession>> GetSessionsByAdapterAsync(string adapterId, CancellationToken cancellationToken = default)
    {
        var sessions = _sessions.Values
            .Where(s => s.AdapterId == adapterId)
            .ToList();
        return Task.FromResult<IReadOnlyList<DeviceSession>>(sessions);
    }

    public Task<IReadOnlyList<DeviceSession>> GetActiveSessionsAsync(CancellationToken cancellationToken = default)
    {
        var activeSessions = _sessions.Values
            .Where(s => s.IsActive && s.ExpiresAt > DateTime.UtcNow)
            .ToList();
        return Task.FromResult<IReadOnlyList<DeviceSession>>(activeSessions);
    }

    public Task ExtendSessionAsync(string sessionId, TimeSpan? extension = null, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            var extendBy = extension ?? _defaultSessionTimeout;
            var extendedSession = session with
            {
                LastActivityAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.Add(extendBy)
            };
            _sessions.AddOrUpdate(sessionId, extendedSession, (_, _) => extendedSession);
        }
        return Task.CompletedTask;
    }

    public Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            var closedSession = session with { IsActive = false };
            _sessions.AddOrUpdate(sessionId, closedSession, (_, _) => closedSession);
            _logger.LogInformation("Closed session {SessionId}", sessionId);
        }
        return Task.CompletedTask;
    }

    public Task CleanupExpiredSessionsAsync(CancellationToken cancellationToken = default)
    {
        var expiredSessions = _sessions.Values
            .Where(s => s.IsActive && s.ExpiresAt <= DateTime.UtcNow)
            .ToList();

        foreach (var session in expiredSessions)
        {
            var expiredSession = session with { IsActive = false };
            _sessions.AddOrUpdate(session.SessionId, expiredSession, (_, _) => expiredSession);
        }

        if (expiredSessions.Any())
        {
            _logger.LogInformation("Cleaned up {Count} expired sessions", expiredSessions.Count);
        }

        return Task.CompletedTask;
    }
}
