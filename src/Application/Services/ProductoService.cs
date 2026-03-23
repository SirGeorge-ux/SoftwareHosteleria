using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio de aplicación para el catálogo de productos.
/// Filtra el catálogo basándose en la franja horaria y la licencia del tenant.
/// </summary>
public class ProductoService : IProductoService
{
    private readonly IProductoRepository _productoRepo;
    private readonly ICategoriaRepository _categoriaRepo;
    private readonly ITenantContext _tenantContext;

    public ProductoService(
        IProductoRepository productoRepo,
        ICategoriaRepository categoriaRepo,
        ITenantContext tenantContext)
    {
        _productoRepo = productoRepo;
        _categoriaRepo = categoriaRepo;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Obtiene el catálogo completo agrupado por categoría, filtrado por la licencia del tenant.
    /// </summary>
    public async Task<IReadOnlyList<CategoriaConProductosDto>> GetCatalogoAsync(FranjaHoraria? franja = null)
    {
        var categorias = await _categoriaRepo.GetConProductosAsync();

        return categorias
            .Where(c => c.Activa)
            .Where(c => !c.FranjaDisponible.HasValue || franja == null || c.FranjaDisponible == franja)
            .OrderBy(c => c.Orden)
            .Select(c => new CategoriaConProductosDto(
                c.Id,
                c.Nombre,
                c.ColorHex,
                c.Orden,
                c.ProductoCategorias
                    .Select(pc => pc.Producto)
                    .Where(p => p.Activo)
                    .Where(p => !p.FranjaDisponible.HasValue || franja == null || p.FranjaDisponible == franja)
                    .OrderBy(p => p.Orden)
                    .Select(p => new ProductoDto(
                        p.Id,
                        p.Nombre,
                        p.Precio,
                        p.FranjaDisponible,
                        p.Orden,
                        p.Activo,
                        p.CodigoCorto,
                        c.Id,
                        c.Nombre
                    ))
                    .ToList()
            ))
            .Where(c => c.Productos.Count > 0) // No mostrar categorías vacías
            .ToList();
    }

    /// <summary>
    /// Obtiene todas las categorías activas.
    /// </summary>
    public async Task<IReadOnlyList<CategoriaDto>> GetCategoriasAsync()
    {
        var categorias = await _categoriaRepo.GetActivasOrdenadosAsync();

        return categorias
            .Select(c => new CategoriaDto(
                c.Id,
                c.Nombre,
                c.ColorHex,
                c.Orden,
                c.FranjaDisponible,
                c.Activa
            ))
            .ToList();
    }
}
