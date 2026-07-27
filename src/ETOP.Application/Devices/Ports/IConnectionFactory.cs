using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.Application.Devices.Ports;

public interface IConnectionFactory
{
    IConnection CreateConnection(ConnectionType type, string endpoint, ConnectionOptions? options = null);
    IReadOnlyList<ConnectionType> SupportedTypes { get; }
}

public record ConnectionOptions
{
    public int? BaudRate { get; init; }
    public string? DataBits { get; init; }
    public string? Parity { get; init; }
    public string? StopBits { get; init; }
    public TimeSpan? Timeout { get; init; }
    public IReadOnlyDictionary<string, string>? Headers { get; init; }
    public AuthenticationConfig? Authentication { get; init; }
}
