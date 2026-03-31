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

        // Datos volátiles en buffer RAM durante la operación
        var ghostData = new GhostData(
            mesa.Id,
            mesa.Numero,
            mesa.Items.Select(i => new { i.NombreProducto, i.Cantidad, i.PrecioUnitario }).ToList(),
            mesa.Items.Sum(i => i.Subtotal),
            DateTime.UtcNow
        );

        await _ghostStorage.SetAsync($"ghost:mesa:{mesaId}", ghostData, TimeSpan.FromHours(12));
        
        // DEV-12 FIX: Código opaco — sin texto que revele la naturaleza de la operación
        await _ghostStorage.PushMetricAsync(mesa.TenantId.ToString(), $"EVT:7A:{mesaId:N}");
    }

    public async Task FinalizeGhostPaymentAsync(Guid mesaId)
    {
        var ghostData = await _ghostStorage.GetAsync<GhostData>($"ghost:mesa:{mesaId}");
        if (ghostData == null) return;

        // Cifrado AES-256 antes de persistencia secundaria
        var jsonData = System.Text.Json.JsonSerializer.Serialize(ghostData);
        var encryptedData = await _encryptionService.EncryptAsync(jsonData);

        var tenantId = _tenantContext.TenantId.ToString();

        await _mongoStorage.SaveEncryptedTicketAsync(tenantId, new { EncryptedPayload = encryptedData });

        // Limpieza inmediata del buffer volátil
        await _ghostStorage.RemoveAsync($"ghost:mesa:{mesaId}");
        
        // Restablecer estado en persistencia principal
        var mesa = await _mesaRepo.GetWithItemsAsync(mesaId);
        if (mesa != null)
        {
            mesa.Liberar(); // Esto limpia items y estado en SQLite
            await _mesaRepo.SaveChangesAsync();
        }

        // DEV-12 FIX: Código opaco de finalización
        await _ghostStorage.PushMetricAsync(tenantId, $"EVT:7F:{mesaId:N}");
    }
}
