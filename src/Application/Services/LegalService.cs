using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Implementación del servicio de cumplimiento legal VeriFactu.
/// Genera hashes encadenados con formato normativo para el Stream A.
/// </summary>
public class LegalService(IEncryptionService encryptionService, ITicketRepository ticketRepo) : ILegalService
{
    public async Task<string> GenerateTicketHashAsync(
        string? cifNif, string serieFactura, long numeroCorrelativo,
        decimal total, string? hashAnterior, DateTime fecha)
    {
        // Formato VeriFactu de encadenamiento de registros:
        // "NIF|SerieFactura|NumFactura|Fecha|Hora|ImporteTotal|HashAnterior"
        // Este formato garantiza que la alteración de cualquier campo rompe la cadena.
        var dataToHash = $"{cifNif ?? ""}|{serieFactura}|{numeroCorrelativo}|" +
                         $"{fecha:yyyy-MM-ddTHH:mm:ss}|{total}|{hashAnterior ?? ""}";

        // Delegación al servicio de Go para hashing SHA-256
        return await encryptionService.GenerateHashAsync(dataToHash);
    }

    public async Task<string> GetLastTicketHashAsync(string tenantId)
    {
        // Obtener el último ticket emitido por este tenant para el encadenamiento
        var lastTicket = await ticketRepo.GetUltimoTicketAsync();
        return lastTicket?.HashActual ?? string.Empty;
    }
}
