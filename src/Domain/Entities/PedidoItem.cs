namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Item individual de un pedido en una mesa.
/// Representa una línea del ticket (ej: "2x Café — 2.00€").
/// </summary>
public class PedidoItem : BaseEntity
{
    public Guid MesaId { get; set; }
    public Guid ProductoId { get; set; }

    /// <summary>Nombre del producto en el momento del pedido (snapshot).</summary>
    public string NombreProducto { get; set; } = string.Empty;

    public int Cantidad { get; set; } = 1;

    /// <summary>Precio unitario en el momento del pedido (snapshot).</summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>Subtotal calculado: Cantidad * PrecioUnitario.</summary>
    public decimal Subtotal => Cantidad * PrecioUnitario;

    /// <summary>Si el item ha sido enviado a cocina.</summary>
    public bool EnviadoACocina { get; set; }

    /// <summary>Si el item es una invitación (precio = 0).</summary>
    public bool EsInvitacion { get; set; }

    /// <summary>Notas especiales para cocina (ej: "Sin vinagre").</summary>
    public string? Notas { get; set; }

    public DateTime HoraPedido { get; set; } = DateTime.UtcNow;

    // Navegación
    public Mesa Mesa { get; set; } = null!;
    public Producto Producto { get; set; } = null!;
}
