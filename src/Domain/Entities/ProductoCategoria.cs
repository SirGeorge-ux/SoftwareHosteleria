using System;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Entidad intermedia explícita para la relación N:M entre Producto y Categoría.
/// Incluye TenantId para cumplir con la Regla I de aislamiento multi-tenant.
/// </summary>
public class ProductoCategoria : BaseEntity
{
    public Guid ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public Guid CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;
}
