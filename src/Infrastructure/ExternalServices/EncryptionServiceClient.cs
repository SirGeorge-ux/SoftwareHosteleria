using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Exceptions;

namespace SoftwareHosteleria.Infrastructure.ExternalServices;

public class EncryptionServiceClient : IEncryptionService
{
    private readonly HttpClient _httpClient;

    public EncryptionServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> EncryptAsync(string plainText)
    {
        var response = await _httpClient.PostAsJsonAsync("encrypt", new { plainText });
        var result = await response.Content.ReadFromJsonAsync<EncryptionResponse>();
        return result?.Result ?? throw new EncryptionServiceUnavailableException(result?.Error ?? "El servicio de cifrado no devolvió resultado");
    }

    public async Task<string> DecryptAsync(string cipherText)
    {
        var response = await _httpClient.PostAsJsonAsync("decrypt", new { cipherText });
        var result = await response.Content.ReadFromJsonAsync<EncryptionResponse>();
        return result?.Result ?? throw new EncryptionServiceUnavailableException(result?.Error ?? "El servicio de descifrado no devolvió resultado");
    }

    public async Task<string> GenerateHashAsync(string data)
    {
        var response = await _httpClient.PostAsJsonAsync("hash", new { data });
        var result = await response.Content.ReadFromJsonAsync<EncryptionResponse>();
        return result?.Result ?? throw new EncryptionServiceUnavailableException(result?.Error ?? "El servicio de hash no devolvió resultado");
    }

    private class EncryptionResponse
    {
        public string? Result { get; set; }
        public string? Error { get; set; }
    }
}
