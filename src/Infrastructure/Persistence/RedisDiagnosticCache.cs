using System.Text.Json;
using StackExchange.Redis;
using System.Net.Http.Json;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Application.Interfaces;

namespace SoftwareHosteleria.Infrastructure.Persistence;

public class RedisDiagnosticCache : IDiagnosticCache
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public RedisDiagnosticCache(string connectionString = "localhost:6379")
    {
        _redis = ConnectionMultiplexer.Connect(connectionString);
        _db = _redis.GetDatabase();
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var json = JsonSerializer.Serialize(value);
        var encrypted = ObfuscatePayload(json, key);
        await _db.StringSetAsync(key, encrypted);
        if (expiry.HasValue) await _db.KeyExpireAsync(key, expiry.Value);
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _db.StringGetAsync(key);
        if (!value.HasValue) return default;
        
        var decrypted = DeobfuscatePayload(value!, key);
        return JsonSerializer.Deserialize<T>(decrypted);
    }

    public async Task RemoveAsync(string key)
    {
        await _db.KeyDeleteAsync(key);
    }

    public async Task PushMetricAsync(string tenantId, string metric)
    {
        // Rule III: Metrics to volatile buffer in Redis (Cifradas DEV-12)
        var listKey = $"metrics:{tenantId}";
        var payload = $"{DateTime.UtcNow:O}|{metric}";
        var obfuscatedMetric = ObfuscatePayload(payload, tenantId); // Cipher using TenantID as key

        await _db.ListRightPushAsync(listKey, obfuscatedMetric);
        // Limpiar después de 24h para mantenerlo volátil
        await _db.KeyExpireAsync(listKey, TimeSpan.FromHours(24));
    }

    /// <summary>
    /// Ofuscación ligera: XOR con la secretKey + Base64
    /// </summary>
    private static string ObfuscatePayload(string payload, string secretKey)
    {
        var inputChars = payload.ToCharArray();
        var keyChars = secretKey.ToCharArray();
        for (int i = 0; i < inputChars.Length; i++)
        {
            inputChars[i] = (char)(inputChars[i] ^ keyChars[i % keyChars.Length]);
        }
        var bytes = System.Text.Encoding.UTF8.GetBytes(new string(inputChars));
        return Convert.ToBase64String(bytes);
    }

    private static string DeobfuscatePayload(string obfuscatedBase64, string secretKey)
    {
        var bytes = Convert.FromBase64String(obfuscatedBase64);
        var inputString = System.Text.Encoding.UTF8.GetString(bytes);
        var inputChars = inputString.ToCharArray();
        var keyChars = secretKey.ToCharArray();
        
        for (int i = 0; i < inputChars.Length; i++)
        {
            inputChars[i] = (char)(inputChars[i] ^ keyChars[i % keyChars.Length]);
        }
        
        return new string(inputChars);
    }
}
