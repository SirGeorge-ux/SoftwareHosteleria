using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class ProductoRepository : Repository<Producto>, IProductoRepository
{
    public ProductoRepository(ApplicationDbContext context, ITenantContext tenantContext) 
        : base(context, tenantContext) { }

    public async Task<IReadOnlyList<Producto>> GetByCategoriaAsync(Guid categoriaId)
    {
        return await Query
            .Include(p => p.ProductoCategorias)
            .Where(p => p.ProductoCategorias.Any(pc => pc.CategoriaId == categoriaId) && p.Activo)
            .OrderBy(p => p.Orden)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Producto>> GetByFranjaAsync(FranjaHoraria franja)
    {
        return await Query
            .Include(p => p.ProductoCategorias)
            .Where(p => p.Activo && (!p.FranjaDisponible.HasValue || p.FranjaDisponible == franja))
            .OrderBy(p => p.Orden)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Producto>> GetActivosConCategoriaAsync()
    {
        return await Query
            .Include(p => p.ProductoCategorias)
            .Where(p => p.Activo)
            .OrderBy(p => p.Orden)
            .ToListAsync();
    }

    public async Task<Producto?> GetByCodigoCortoAsync(string codigoCorto)
    {
        return await Query
            .Include(p => p.ProductoCategorias)
            .FirstOrDefaultAsync(p => p.CodigoCorto == codigoCorto && p.Activo);
    }
}
