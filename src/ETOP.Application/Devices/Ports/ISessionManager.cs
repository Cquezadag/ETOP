namespace ETOP.Application.Devices.Ports;

public interface ISessionManager
{
    Task<DeviceSession> GetOrCreateSessionAsync(string adapterId, Guid deviceId, CancellationToken cancellationToken = default);
    Task<DeviceSession?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceSession>> GetSessionsByAdapterAsync(string adapterId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceSession>> GetActiveSessionsAsync(CancellationToken cancellationToken = default);
    Task ExtendSessionAsync(string sessionId, TimeSpan? extension = null, CancellationToken cancellationToken = default);
    Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default);
    Task CleanupExpiredSessionsAsync(CancellationToken cancellationToken = default);
}

public record DeviceSession
{
    public string SessionId { get; init; } = string.Empty;
    public string AdapterId { get; init; } = string.Empty;
    public Guid DeviceId { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime LastActivityAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public bool IsActive { get; init; }
    public int CommandsSent { get; init; }
    public int TelemetryReceived { get; init; }
}
