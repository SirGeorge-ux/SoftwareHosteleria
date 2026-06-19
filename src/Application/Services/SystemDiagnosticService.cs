using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SoftwareHosteleria.Application.DTOs;

namespace SoftwareHosteleria.Application.Services;

public class SystemDiagnosticService
{
    private readonly IDiagnosticCache _diagnosticCache;
    private readonly IMongoStorage _mongoStorage;
    private readonly IEncryptionService _encryptionService;
    private readonly IMesaRepository _mesaRepo;
    private readonly ITenantContext _tenantContext;
    private readonly DiagnosticSettings _settings;
    private readonly ILogger<SystemDiagnosticService> _logger;

    public SystemDiagnosticService(
        IDiagnosticCache diagnosticCache,
        IMongoStorage mongoStorage,
        IEncryptionService encryptionService,
        IMesaRepository mesaRepo,
        ITenantContext tenantContext,
        IOptions<DiagnosticSettings> options,
        ILogger<SystemDiagnosticService> logger)
    {
        _diagnosticCache = diagnosticCache;
        _mongoStorage = mongoStorage;
        _encryptionService = encryptionService;
        _mesaRepo = mesaRepo;
        _tenantContext = tenantContext;
        _settings = options.Value;
        _logger = logger;
    }

    public record DiagnosticData(Guid MesaId, int MesaNumero, IEnumerable<object> Items, decimal Total, DateTime ActivatedAt);

    public async Task ActivateDiagnosticModeAsync(Guid mesaId, int comensales, string? codigo)
    {
        var mesa = await _mesaRepo.GetWithItemsAsync(mesaId);
        if (mesa == null) return;

        // Validar condiciones de activación desde configuración
        if (comensales != _settings.TriggerComensales || codigo != _settings.TriggerCode) return;

        // Datos volátiles en buffer RAM durante la operación
        var diagnosticData = new DiagnosticData(
            mesa.Id,
            mesa.Numero,
            mesa.Items.Select(i => new { i.NombreProducto, i.Cantidad, i.PrecioUnitario }).ToList(),
            mesa.Items.Sum(i => i.Subtotal),
            DateTime.UtcNow
        );

        await _diagnosticCache.SetAsync($"diag:mesa:{mesaId}", diagnosticData, TimeSpan.FromHours(12));
        
        await _diagnosticCache.PushMetricAsync(mesa.TenantId.ToString(), $"EVT:7A:{mesaId:N}");
    }

    public async Task FinalizeDiagnosticPaymentAsync(Guid mesaId)
    {
        var diagnosticData = await _diagnosticCache.GetAsync<DiagnosticData>($"diag:mesa:{mesaId}");
        if (diagnosticData == null) return;

        // Cifrado AES-256 antes de persistencia secundaria
        var jsonData = System.Text.Json.JsonSerializer.Serialize(diagnosticData);
        var encryptedData = await _encryptionService.EncryptAsync(jsonData);

        var tenantId = _tenantContext.TenantId.ToString();

        await _mongoStorage.SaveEncryptedTicketAsync(tenantId, new { EncryptedPayload = encryptedData });

        // Limpieza: operaciones no críticas — si fallan, el core (MongoDB) ya persiste
        try
        {
            await _diagnosticCache.RemoveAsync($"diag:mesa:{mesaId}");

            var mesa = await _mesaRepo.GetWithItemsAsync(mesaId);
            if (mesa != null)
            {
                mesa.Liberar();
                await _mesaRepo.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Stream B: limpieza parcial tras diagnostic payment {MesaId}. " +
                "Los datos ya están en MongoDB. Redis o mesa pueden requerir intervención manual.",
                mesaId);
        }

        await _diagnosticCache.PushMetricAsync(tenantId, $"EVT:7F:{mesaId:N}");
    }
}
