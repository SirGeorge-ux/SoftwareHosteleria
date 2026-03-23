namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Línea individual de una comanda de cocina.
/// </summary>
public class ComandaLinea : BaseEntity
{
    public Guid ComandaId { get; set; }
    public Guid ProductoId { get; set; }

    public string NombreProducto { get; set; } = string.Empty;
    public int Cantidad { get; set; }

    /// <summary>Notas específicas para este item (ej: "Sin vinagre", "Poco hecho").</summary>
    public string? Notas { get; set; }

    /// <summary>Si esta línea fue eliminada/tachada de la comanda.</summary>
    public bool Eliminada { get; set; }

    /// <summary>Motivo de eliminación si aplica (ej: "Línea eliminada: 2 x M. Pringo").</summary>
    public string? MotivoEliminacion { get; set; }

    // Navegación
    public Comanda Comanda { get; set; } = null!;
    public Producto Producto { get; set; } = null!;
}
