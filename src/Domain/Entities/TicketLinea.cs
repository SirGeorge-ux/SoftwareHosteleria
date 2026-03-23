namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Línea individual de un ticket (snapshot del pedido en el momento de facturación).
/// </summary>
public class TicketLinea : BaseEntity
{
    public Guid TicketId { get; set; }
    public Guid ProductoId { get; set; }

    public string NombreProducto { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }

    /// <summary>Porcentaje de IVA aplicado a esta línea.</summary>
    public decimal PorcentajeIVA { get; set; } = 10m; // IVA reducido hostelería

    // Navegación
    public Ticket Ticket { get; set; } = null!;
}
