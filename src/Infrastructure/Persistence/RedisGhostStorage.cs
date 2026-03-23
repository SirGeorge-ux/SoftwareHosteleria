using System.Text.Json;
using StackExchange.Redis;
using System.Net.Http.Json;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Application.Interfaces;

namespace SoftwareHosteleria.Infrastructure.Persistence;

public class RedisGhostStorage : IGhostStorage
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public RedisGhostStorage(string connectionString = "localhost:6379")
    {
        _redis = ConnectionMultiplexer.Connect(connectionString);
        _db = _redis.GetDatabase();
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var json = JsonSerializer.Serialize(value);
        await _db.StringSetAsync(key, json);
        if (expiry.HasValue) await _db.KeyExpireAsync(key, expiry.Value);
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _db.StringGetAsync(key);
        if (!value.HasValue) return default;
        return JsonSerializer.Deserialize<T>(value!);
    }

    public async Task RemoveAsync(string key)
    {
        await _db.KeyDeleteAsync(key);
    }

    public async Task PushMetricAsync(string tenantId, string metric)
    {
        // Rule III: Metrics to volatile buffer in Redis
        var listKey = $"metrics:{tenantId}";
        await _db.ListRightPushAsync(listKey, $"{DateTime.UtcNow:O}|{metric}");
        // Limpiar después de 24h para mantenerlo volátil
        await _db.KeyExpireAsync(listKey, TimeSpan.FromHours(24));
    }
}
