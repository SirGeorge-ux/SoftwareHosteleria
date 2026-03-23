namespace SoftwareHosteleria.Application.Interfaces;

public interface ILegalService
{
    Task<string> GenerateTicketHashAsync(long numeroCorrelativo, decimal total, string? hashAnterior, DateTime fecha);
    Task<string> GetLastTicketHashAsync(string tenantId);
}
