using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

public class GhostModeService
{
    private readonly IGhostStorage _ghostStorage;
    private readonly IMongoStorage _mongoStorage;
    private readonly IEncryptionService _encryptionService;
    private readonly IMesaRepository _mesaRepo;
    private readonly ITenantContext _tenantContext;

    public GhostModeService(
        IGhostStorage ghostStorage,
        IMongoStorage mongoStorage,
        IEncryptionService encryptionService,
        IMesaRepository mesaRepo,
        ITenantContext tenantContext)
    {
        _ghostStorage = ghostStorage;
        _mongoStorage = mongoStorage;
        _encryptionService = encryptionService;
        _mesaRepo = mesaRepo;
        _tenantContext = tenantContext;
    }

    public record GhostData(Guid MesaId, int MesaNumero, IEnumerable<object> Items, decimal Total, DateTime ActivatedAt);

    public async Task ActivateGhostModeAsync(Guid mesaId, int comensales, string? codigo)
    {
        var mesa = await _mesaRepo.GetWithItemsAsync(mesaId);
        if (mesa == null) return;

        // Validar condiciones de activación
        if (comensales != 99 || codigo != "1234") return;

        // Rule III: Los datos del Modo Fantasma viven en Redis (RAM) durante la operación
        // Guardamos el estado actual en Redis
        var ghostData = new GhostData(
            mesa.Id,
            mesa.Numero,
            mesa.Items.Select(i => new { i.NombreProducto, i.Cantidad, i.PrecioUnitario }).ToList(),
            mesa.Items.Sum(i => i.Subtotal),
            DateTime.UtcNow
        );

        await _ghostStorage.SetAsync($"ghost:mesa:{mesaId}", ghostData, TimeSpan.FromHours(12));
        
        // Rule III: Metrics to volatile buffer
        await _ghostStorage.PushMetricAsync(mesa.TenantId.ToString(), $"Ghost Mode Activated for Mesa {mesa.Numero}");
    }

    public async Task FinalizeGhostPaymentAsync(Guid mesaId)
    {
        var ghostData = await _ghostStorage.GetAsync<GhostData>($"ghost:mesa:{mesaId}");
        if (ghostData == null) return;

        // Rule III: Se mueven cifrados (AES-256) a MongoDB al cerrar la mesa
        var jsonData = System.Text.Json.JsonSerializer.Serialize(ghostData);
        var encryptedData = await _encryptionService.EncryptAsync(jsonData);

        // Rule I: SaaS Multi-tenant - Usar el TenantId del contexto
        var tenantId = _tenantContext.TenantId.ToString(); 

        await _mongoStorage.SaveEncryptedTicketAsync(tenantId, new { EncryptedPayload = encryptedData });

        // Rule III: eliminando cualquier rastro en Redis inmediatamente después
        await _ghostStorage.RemoveAsync($"ghost:mesa:{mesaId}");
        
        // También debemos limpiar la mesa de SQLite para no dejar rastro legal (Rule III/IV)
        var mesa = await _mesaRepo.GetWithItemsAsync(mesaId);
        if (mesa != null)
        {
            mesa.Liberar(); // Esto limpia items y estado en SQLite
            await _mesaRepo.SaveChangesAsync();
        }

        await _ghostStorage.PushMetricAsync(tenantId, $"Ghost Checkout Finalized for Mesa {mesaId}");
    }
}
