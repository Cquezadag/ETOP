using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;

namespace ETOP.AdapterSDK.Base;

public abstract class ConnectionBase : IConnection
{
    public string ConnectionId { get; } = Guid.NewGuid().ToString();
    public abstract ConnectionType Type { get; }
    public bool IsConnected { get; protected set; }
    public string Endpoint { get; }
    public DateTime ConnectedAt { get; }
    public DateTime? LastActivityAt { get; protected set; }

    protected ConnectionBase(string endpoint)
    {
        Endpoint = endpoint;
        ConnectedAt = DateTime.UtcNow;
    }

    public virtual async Task<ConnectionTestResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await OnTestConnectionAsync(cancellationToken);
            return new ConnectionTestResult { Success = true, Latency = TimeSpan.Zero };
        }
        catch (Exception ex)
        {
            return new ConnectionTestResult { Success = false, Error = ex.Message };
        }
    }

    public virtual async Task SendAsync(byte[] data, CancellationToken cancellationToken = default)
    {
        await OnSendAsync(data, cancellationToken);
        LastActivityAt = DateTime.UtcNow;
    }

    public virtual async Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        var result = await OnReceiveAsync(cancellationToken);
        LastActivityAt = DateTime.UtcNow;
        return result;
    }

    public virtual async Task<byte[]> SendAndReceiveAsync(byte[] data, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var result = await OnSendAndReceiveAsync(data, timeout, cancellationToken);
        LastActivityAt = DateTime.UtcNow;
        return result;
    }

    public virtual void Dispose()
    {
        IsConnected = false;
        GC.SuppressFinalize(this);
    }

    protected abstract Task OnTestConnectionAsync(CancellationToken cancellationToken);
    protected abstract Task OnSendAsync(byte[] data, CancellationToken cancellationToken);
    protected abstract Task<byte[]> OnReceiveAsync(CancellationToken cancellationToken);
    protected abstract Task<byte[]> OnSendAndReceiveAsync(byte[] data, TimeSpan? timeout, CancellationToken cancellationToken);
}
