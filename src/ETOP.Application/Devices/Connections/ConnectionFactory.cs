using ETOP.Application.Devices.Connections;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;

namespace ETOP.Application.Devices.Connections;

public class ConnectionFactory : IConnectionFactory
{
    public IReadOnlyList<ConnectionType> SupportedTypes { get; } = new[]
    {
        ConnectionType.TCP,
        ConnectionType.UDP,
        ConnectionType.SSH,
        ConnectionType.Serial,
        ConnectionType.REST,
        ConnectionType.MQTT,
        ConnectionType.SIP,
        ConnectionType.WebSocket
    };

    public IConnection CreateConnection(ConnectionType type, string endpoint, ConnectionOptions? options = null)
    {
        return type switch
        {
            ConnectionType.TCP => new TcpConnection(endpoint),
            ConnectionType.UDP => new UdpConnection(endpoint),
            ConnectionType.SSH => new SshConnection(endpoint),
            ConnectionType.Serial => new SerialConnection(endpoint),
            ConnectionType.REST => new RestConnection(endpoint),
            ConnectionType.MQTT => new MqttConnection(endpoint),
            ConnectionType.SIP => new SipConnection(endpoint),
            ConnectionType.WebSocket => new WebSocketConnection(endpoint),
            _ => throw new NotSupportedException($"Connection type {type} is not supported")
        };
    }
}
