using System.Text.Json;
using ETOP.Application.Common.Interfaces;
using ETOP.Infrastructure.Persistence.Interfaces;

namespace ETOP.Infrastructure.Services;

public class CacheService : ICacheService
{
    private readonly IRedisConnectionFactory _connectionFactory;

    public CacheService(IRedisConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        var db = _connectionFactory.GetConnection().GetDatabase();
        var value = await db.StringGetAsync(key);
        if (value.IsNullOrEmpty) return null;
        return JsonSerializer.Deserialize<T>(value!);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default) where T : class
    {
        var db = _connectionFactory.GetConnection().GetDatabase();
        var json = JsonSerializer.Serialize(value);
        await db.StringSetAsync(key, json, expiry);
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        var db = _connectionFactory.GetConnection().GetDatabase();
        await db.KeyDeleteAsync(key);
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken ct = default)
    {
        var db = _connectionFactory.GetConnection().GetDatabase();
        return await db.KeyExistsAsync(key);
    }
}
