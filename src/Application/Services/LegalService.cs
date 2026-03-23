using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

public class LegalService : ILegalService
{
    private readonly IEncryptionService _encryptionService;
    private readonly ITicketRepository _ticketRepo;

    public LegalService(IEncryptionService encryptionService, ITicketRepository ticketRepo)
    {
        _encryptionService = encryptionService;
        _ticketRepo = ticketRepo;
    }

    public async Task<string> GenerateTicketHashAsync(long numeroCorrelativo, decimal total, string? hashAnterior, DateTime fecha)
    {
        // Rule IV: Encadenamiento de registros mediante Hash (Ticket anterior + Ticket actual)
        // Formato simplificado VeriFactu: "NIF|NumSerie|NumFactura|Fecha|Hora|ImporteTotal|HashAnterior"
        var dataToHash = $"{numeroCorrelativo}|{fecha:yyyy-MM-ddTHH:mm:ss}|{total}|{hashAnterior ?? ""}";
        
        // Rule V: Go se encargará del cifrado/hashing
        return await _encryptionService.GenerateHashAsync(dataToHash);
    }

    public async Task<string> GetLastTicketHashAsync(string tenantId)
    {
        // Obtener el último ticket emitido por este tenant para el encadenamiento
        var lastTicket = await _ticketRepo.GetUltimoTicketAsync();
        return lastTicket?.HashActual ?? string.Empty;
    }
}
