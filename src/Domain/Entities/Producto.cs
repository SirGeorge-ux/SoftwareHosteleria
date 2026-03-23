using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Producto del catálogo (ej: Café, Mojito, Absolut...).
/// Asociado a una Categoría y con precio que puede variar por franja horaria.
/// </summary>
public class Producto : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción corta opcional.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Precio base del producto.</summary>
    public decimal Precio { get; set; }

    /// <summary>Franja horaria en la que este producto está disponible. Null = siempre.</summary>
    public FranjaHoraria? FranjaDisponible { get; set; }

    /// <summary>Orden de visualización dentro de su categoría.</summary>
    public int Orden { get; set; }

    /// <summary>Si el producto está activo y visible en el POS.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Código corto para búsqueda rápida (ej: "CAF", "MOJ").</summary>
    public string? CodigoCorto { get; set; }

    // Relaciones (N:M explicita para Regla I)
    public ICollection<ProductoCategoria> ProductoCategorias { get; set; } = new List<ProductoCategoria>();
}
