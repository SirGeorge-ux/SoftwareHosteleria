using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

public record FacturarMesaRequest(
    Guid MesaId,
    MetodoPago MetodoPago,
    int Comensales, // 99 for Ghost Mode
    string? CodigoComando // "1234" for Ghost Mode
);
