namespace SoftwareHosteleria.Application.Interfaces;

/// <summary>
/// Servicio de cumplimiento legal VeriFactu.
/// Gestiona el encadenamiento de hashes y la generación de firmas digitales
/// para los tickets del Stream A.
/// </summary>
public interface ILegalService
{
    /// <summary>
    /// Genera el hash SHA-256 del ticket actual encadenando con el hash anterior.
    /// Formato VeriFactu: "NIF|SerieFactura|NumFactura|Fecha|Hora|ImporteTotal|HashAnterior"
    /// </summary>
    Task<string> GenerateTicketHashAsync(
        string? cifNif, string serieFactura, long numeroCorrelativo,
        decimal total, string? hashAnterior, DateTime fecha);

    /// <summary>
    /// Obtiene el hash del último ticket emitido por el tenant para el encadenamiento.
    /// </summary>
    Task<string> GetLastTicketHashAsync(string tenantId);
}
