namespace SoftwareHosteleria.Application.DTOs;

public record PedidoItemDto(
    Guid Id,
    Guid ProductoId,
    string NombreProducto,
    int Cantidad,
    decimal PrecioUnitario,
    decimal Subtotal,
    bool EnviadoACocina,
    bool EsInvitacion,
    string? Notas,
    DateTime HoraPedido
);

public record AgregarProductoRequest(
    Guid MesaId,
    Guid ProductoId,
    int Cantidad = 1,
    string? Notas = null,
    bool EsInvitacion = false
);
