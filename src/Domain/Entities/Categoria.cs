using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Categoría de productos (ej: BEBIDAS, VINOS, COCKTAILS, VODKAS...).
/// Define el color del grid en la pantalla POS y el orden de visualización.
/// </summary>
public class Categoria : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Color hexadecimal para el fondo del grid POS (ej: "#2E8B57").</summary>
    public string ColorHex { get; set; } = "#333333";

    /// <summary>Orden de visualización en el grid (menor = primero).</summary>
    public int Orden { get; set; }

    /// <summary>Franja horaria en la que esta categoría está disponible. Null = siempre disponible.</summary>
    public FranjaHoraria? FranjaDisponible { get; set; }

    /// <summary>Si la categoría está activa y visible en el POS.</summary>
    public bool Activa { get; set; } = true;

    // Relaciones (N:M explicita    // Relaciones (N:M explicita para Regla I)
    public ICollection<ProductoCategoria> ProductoCategorias { get; set; } = new List<ProductoCategoria>();
}
