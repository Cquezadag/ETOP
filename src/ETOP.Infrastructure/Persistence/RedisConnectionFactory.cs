using ETOP.Infrastructure.Persistence.Interfaces;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;

namespace ETOP.Infrastructure.Persistence;

public class RedisConnectionFactory : IRedisConnectionFactory, IDisposable
{
    private readonly Lazy<ConnectionMultiplexer> _connection;
    private readonly string _connectionString;

    public RedisConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        _connection = new Lazy<ConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(_connectionString));
    }

    public IConnectionMultiplexer GetConnection() => _connection.Value;

    public void Dispose()
    {
        if (_connection.IsValueCreated)
        {
            _connection.Value.Dispose();
        }
    }
}
