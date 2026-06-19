using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

public record MesaDto(
    Guid Id,
    int Numero,
    string? Nombre,
    EstadoMesa Estado,
    int Comensales,
    DateTime? HoraApertura,
    string? NombreEmpleado,
    decimal TotalActual,
    int TotalItems,
    bool IsSystemDiagnostic
);

public record AbrirMesaRequest(
    int Numero,
    int Comensales,
    string? CodigoComando,
    Guid? EmpleadoId
);

public record MesaDetalleDto(
    Guid Id,
    int Numero,
    string? Nombre,
    EstadoMesa Estado,
    int Comensales,
    DateTime? HoraApertura,
    string? NombreEmpleado,
    List<PedidoItemDto> Items,
    decimal Total,
    bool IsSystemDiagnostic
);
