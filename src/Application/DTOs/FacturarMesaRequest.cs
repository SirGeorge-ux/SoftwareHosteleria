using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

public record FacturarMesaRequest(
    Guid MesaId,
    MetodoPago MetodoPago,
    int Comensales,
    string? CodigoComando,
    string? PinGestor // Tercer factor de autenticación especial
);
