namespace SoftwareHosteleria.Application.Interfaces;

public interface IDiagnosticCache
{
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);
    Task<T?> GetAsync<T>(string key);
    Task RemoveAsync(string key);
    Task PushMetricAsync(string tenantId, string metric); // Rule III: metrics to volatile buffer
}
