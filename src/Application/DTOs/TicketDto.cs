namespace SoftwareHosteleria.Application.DTOs;

/// <summary>
/// DTO de respuesta de facturación con datos fiscales del ticket emitido.
/// </summary>
public record TicketDto(
    Guid Id,
    long NumeroCorrelativo,
    string NumeroFacturaCompleto,
    decimal Total,
    decimal BaseImponible,
    decimal TotalIVA,
    string HashVeriFactu,
    string? RazonSocialEmisor,
    string? CifNifEmisor,
    string? CodigoQR
);
