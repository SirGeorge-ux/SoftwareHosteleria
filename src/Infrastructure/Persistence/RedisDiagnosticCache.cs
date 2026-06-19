using System.Collections.Concurrent;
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
    private readonly ConcurrentQueue<(string TenantId, string Metric)> _metricBuffer = new();
    private readonly SemaphoreSlim _drainLock = new(1, 1);
    private const int MaxBufferSize = 10000;

    public RedisDiagnosticCache(IConnectionMultiplexer redis)
    {
        _redis = redis;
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
        // Intentar drenar métricas pendientes primero
        await DrainBufferAsync();

        var listKey = $"metrics:{tenantId}";
        var payload = $"{DateTime.UtcNow:O}|{metric}";
        var obfuscatedMetric = ObfuscatePayload(payload, tenantId);

        try
        {
            await _db.ListRightPushAsync(listKey, obfuscatedMetric);
            await _db.KeyExpireAsync(listKey, TimeSpan.FromHours(24));
        }
        catch (RedisException)
        {
            // Redis no disponible — guardar en buffer local
            if (_metricBuffer.Count < MaxBufferSize)
            {
                _metricBuffer.Enqueue((tenantId, metric));
            }
            // Si el buffer está lleno, la métrica se pierde (evitar OOM)
        }
        catch (RedisTimeoutException)
        {
            // Timeout también es indisponibilidad
            if (_metricBuffer.Count < MaxBufferSize)
            {
                _metricBuffer.Enqueue((tenantId, metric));
            }
        }
        catch (Exception ex) when (ex is not RedisException and not RedisTimeoutException)
        {
            // Otras excepciones (ej. OOM, serialización) no deben buferearse
            throw;
        }
    }

    /// <summary>
    /// Drena el buffer local de métricas hacia Redis.
    /// Si Redis sigue caído, las métricas se reencolan y el drenaje se detiene.
    /// Solo un hilo drena a la vez para evitar duplicados.
    /// </summary>
    private async Task DrainBufferAsync()
    {
        if (!await _drainLock.WaitAsync(0)) return; // Ya hay un drenaje en curso

        try
        {
            while (_metricBuffer.TryDequeue(out var entry))
            {
                try
                {
                    var listKey = $"metrics:{entry.TenantId}";
                    var payload = $"{DateTime.UtcNow:O}|{entry.Metric}";
                    var obfuscatedMetric = ObfuscatePayload(payload, entry.TenantId);
                    await _db.ListRightPushAsync(listKey, obfuscatedMetric);
                    await _db.KeyExpireAsync(listKey, TimeSpan.FromHours(24));
                }
                catch (RedisException)
                {
                    // Redis sigue caído — reencolar y detener
                    _metricBuffer.Enqueue(entry);
                    break;
                }
                catch (RedisTimeoutException)
                {
                    _metricBuffer.Enqueue(entry);
                    break;
                }
            }
        }
        finally
        {
            _drainLock.Release();
        }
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
