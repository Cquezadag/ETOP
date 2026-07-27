using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Ports;

public interface IConnectionPool
{
    Task<IConnection> AcquireAsync(string adapterId, ConnectionType type, string endpoint, CancellationToken cancellationToken = default);
    Task ReleaseAsync(string connectionId, CancellationToken cancellationToken = default);
    Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetIdleCountAsync(CancellationToken cancellationToken = default);
    Task CleanupStaleConnectionsAsync(TimeSpan maxIdleTime, CancellationToken cancellationToken = default);
}
