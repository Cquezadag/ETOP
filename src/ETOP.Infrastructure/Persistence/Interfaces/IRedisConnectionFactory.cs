using StackExchange.Redis;

namespace ETOP.Infrastructure.Persistence.Interfaces;

public interface IRedisConnectionFactory
{
    IConnectionMultiplexer GetConnection();
}
